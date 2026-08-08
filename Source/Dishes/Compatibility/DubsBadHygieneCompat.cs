using System;
using System.Reflection;
using Verse;

namespace Dishes.Compatibility
{
  /// <summary>
  /// Handles optional integration with Dubs Bad Hygiene water system
  /// Uses reflection to call DBH's pipe network methods
  /// </summary>
  public static class DubsBadHygieneCompat
  {
    private static bool isLoaded;
    private static Type compPipeType;
    private static PropertyInfo pipeNetProperty;
    private static MethodInfo pullWaterMethod;
    private static MethodInfo pushSewageMethod;

    static DubsBadHygieneCompat()
    {
      isLoaded = ModsConfig.IsActive("dubwise.dubsbadhygiene");

      if (isLoaded)
      {
        try
        {
          // Get DBH types via reflection
          Assembly dbhAssembly = null;
          foreach (var mod in LoadedModManager.RunningMods)
          {
            foreach (var assembly in mod.assemblies.loadedAssemblies)
            {
              var name = assembly.GetName().Name;
              if (name == "BadHygiene" || name == "DubsBadHygiene")
              {
                dbhAssembly = assembly;
                break;
              }
            }
            if (dbhAssembly != null)
              break;
          }

          if (dbhAssembly != null)
          {
            compPipeType = dbhAssembly.GetType("DubsBadHygiene.CompPipe");
            var plumbingNetType = dbhAssembly.GetType("DubsBadHygiene.PlumbingNet");

            if (compPipeType != null)
            {
              pipeNetProperty = compPipeType.GetProperty("pipeNet");
            }

            if (plumbingNetType != null)
            {
              // PullWater(float amount, out ContaminationLevel contam)
              pullWaterMethod = plumbingNetType.GetMethod("PullWater");
              // PushSewage(float amount, ContaminationLevel contam)
              pushSewageMethod = plumbingNetType.GetMethod("PushSewage");
            }

            Log.Message("[Dishes] DBH integration initialized successfully");
          }
          else
          {
            Log.Warning("[Dishes] DBH detected but assembly not found");
          }
        }
        catch (Exception e)
        {
          Log.Error($"[Dishes] Failed to initialize DBH integration: {e}");
        }
      }
    }

    /// <summary>
    /// Check if building has water available (without consuming it)
    /// </summary>
    public static bool HasWaterAvailable(Building building, float amount)
    {
      if (!isLoaded || compPipeType == null || pipeNetProperty == null)
      {
        return true; // No DBH = always has water
      }

      try
      {
        // Get CompPipe from building using reflection
        var getCompMethod = typeof(ThingWithComps)
          .GetMethod("GetComp")
          .MakeGenericMethod(compPipeType);
        var compPipe = getCompMethod.Invoke(building, null);

        if (compPipe == null)
        {
          return true; // No pipe = no water requirement
        }

        // Get pipeNet from CompPipe
        var pipeNet = pipeNetProperty.GetValue(compPipe);

        if (pipeNet == null)
        {
          return false; // Pipe exists but not connected
        }

        // Check if there's enough water without consuming it
        var waterStorageProp = pipeNet.GetType().GetProperty("WaterStorage");
        if (waterStorageProp != null)
        {
          float waterStorage = (float)waterStorageProp.GetValue(pipeNet);
          return waterStorage >= amount;
        }

        // If we can't check, assume water is available
        return true;
      }
      catch (Exception e)
      {
        Log.Error($"[Dishes] Error in HasWaterAvailable: {e}");
        return true; // Fail safe - allow the job
      }
    }

    /// <summary>
    /// Try to pull water from pipe network and push sewage
    /// </summary>
    public static bool TryConsumeWater(Building building, float amount)
    {
      if (!isLoaded || compPipeType == null || pipeNetProperty == null || pullWaterMethod == null)
      {
        return true; // No DBH = always succeed
      }

      try
      {
        // Get CompPipe from building using reflection
        var getCompMethod = typeof(ThingWithComps)
          .GetMethod("GetComp")
          .MakeGenericMethod(compPipeType);
        var compPipe = getCompMethod.Invoke(building, null);

        if (compPipe == null)
        {
          return true; // No pipe = always succeed
        }

        // Get pipeNet from CompPipe
        var pipeNet = pipeNetProperty.GetValue(compPipe);

        if (pipeNet == null)
        {
          Log.Warning("[Dishes] CompPipe exists but no pipe network connected!");
          return false;
        }

        // Call PullWater(float amount, out ContaminationLevel contam)
        object[] pullArgs = new object[] { amount, null };
        bool pulledWater = (bool)pullWaterMethod.Invoke(pipeNet, pullArgs);

        if (!pulledWater)
        {
          Log.Warning(
            $"[Dishes] Failed to pull {amount}L water from pipe network - not enough water in system"
          );
          return false;
        }

        // Push sewage out (same amount)
        if (pushSewageMethod != null)
        {
          object[] pushArgs = new object[] { amount };
          bool pushedSewage = (bool)pushSewageMethod.Invoke(pipeNet, pushArgs);
          if (!pushedSewage)
          {
            Log.Warning(
              $"[Dishes] Failed to push {amount}L sewage - sewage system full or not connected!"
            );
            return false; // Fail the wash if sewage can't be pushed
          }
        }

        return true;
      }
      catch (Exception e)
      {
        Log.Error($"[Dishes] Error in TryConsumeWater: {e}");
        return false;
      }
    }
  }
}
