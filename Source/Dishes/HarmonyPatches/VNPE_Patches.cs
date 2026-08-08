using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Dishes
{
  /// <summary>
  /// Harmony patches for Vanilla Nutrient Paste Expanded compatibility.
  /// Patches are applied conditionally at runtime if VNPE is loaded.
  /// </summary>
  public static class VNPE_Patches
  {
    private static Harmony harmonyInstance = null;
    private static Type tapType = null;
    private static Type feederCompType = null;

    public static void ApplyPatches(Harmony harmony)
    {
      // Check if VNPE is loaded
      if (!ModsConfig.IsActive("VanillaExpanded.VNutrientE"))
      {
        return;
      }

      harmonyInstance = harmony;

      // Delay patch application until game is fully loaded to avoid threading issues
      LongEventHandler.ExecuteWhenFinished(ApplyPatchesDelayed);
    }

    private static void ApplyPatchesDelayed()
    {
      Log.Message("[Dishes] VNPE detected, applying compatibility patches...");

      // Get VNPE types via reflection
      tapType = AccessTools.TypeByName("VNPE.Building_NutrientPasteTap");
      feederCompType = AccessTools.TypeByName("PipeSystem.CompConvertToThing");

      if (tapType != null)
      {
        PatchTap(harmonyInstance);
      }
      else
      {
        Log.Warning("[Dishes] Could not find VNPE.Building_NutrientPasteTap type");
      }

      if (feederCompType != null)
      {
        PatchFeeder(harmonyInstance);
      }
      else
      {
        Log.Warning("[Dishes] Could not find PipeSystem.CompConvertToThing type");
      }

      Log.Message("[Dishes] VNPE compatibility patches applied!");
    }

    private static void PatchTap(Harmony harmony)
    {
      // Patch HasEnoughFeedstockInHoppers to check for bowls
      MethodInfo hasEnoughMethod = AccessTools.Method(tapType, "HasEnoughFeedstockInHoppers");
      if (hasEnoughMethod != null)
      {
        harmony.Patch(
          hasEnoughMethod,
          postfix: new HarmonyMethod(typeof(VNPE_Patches), nameof(HasEnoughFeedstockInHoppers_Postfix))
        );
      }

      // Patch TryDispenseFoodOverride to consume bowls (single meal dispensing)
      MethodInfo dispenseMethod = AccessTools.Method(tapType, "TryDispenseFoodOverride");
      if (dispenseMethod != null)
      {
        harmony.Patch(
          dispenseMethod,
          postfix: new HarmonyMethod(typeof(VNPE_Patches), nameof(TryDispenseFoodOverride_Postfix))
        );
      }

      // Patch TryDropFood to check and consume bowls (Extract 5/10/20 meals buttons)
      MethodInfo dropFoodMethod = AccessTools.Method(tapType, "TryDropFood", new Type[] { typeof(int) });
      if (dropFoodMethod != null)
      {
        harmony.Patch(
          dropFoodMethod,
          prefix: new HarmonyMethod(typeof(VNPE_Patches), nameof(TryDropFood_Prefix))
        );
      }
      else
      {
        Log.Warning("[Dishes] Could not find VNPE.Building_NutrientPasteTap.TryDropFood method");
      }
    }

    private static void PatchFeeder(Harmony harmony)
    {
      // Patch OutputResource to consume bowls when meals are dispensed
      MethodInfo outputMethod = AccessTools.Method(feederCompType, "OutputResource");
      if (outputMethod != null)
      {
        harmony.Patch(
          outputMethod,
          prefix: new HarmonyMethod(typeof(VNPE_Patches), nameof(OutputResource_Prefix))
        );
      }
    }

    // Postfix for Building_NutrientPasteTap.HasEnoughFeedstockInHoppers
    public static void HasEnoughFeedstockInHoppers_Postfix(Building __instance, ref bool __result)
    {
      if (!__result)
        return;

      CompBowlStorage comp = __instance.TryGetComp<CompBowlStorage>();
      if (comp != null && comp.BowlsInStorage() <= 0)
        __result = false;
    }

    // Postfix for Building_NutrientPasteTap.TryDispenseFoodOverride (single meal)
    public static void TryDispenseFoodOverride_Postfix(Building __instance, Thing __result)
    {
      if (__result == null)
        return;

      CompBowlStorage comp = __instance.TryGetComp<CompBowlStorage>();
      comp?.ConsumeBowls(__result.stackCount);
    }

    // Prefix for Building_NutrientPasteTap.TryDropFood (Extract 5/10/20 meals)
    public static bool TryDropFood_Prefix(Building __instance, int amount)
    {
      CompBowlStorage comp = __instance.TryGetComp<CompBowlStorage>();
      if (comp == null)
        return true; // No bowl storage, let it proceed

      int bowlsAvailable = comp.BowlsInStorage();
      if (bowlsAvailable < amount)
      {
        // Not enough bowls - block the action
        Messages.Message(
          $"Not enough dishes to extract {amount} meals. Need {amount}, have {bowlsAvailable}.",
          __instance,
          MessageTypeDefOf.RejectInput,
          false
        );
        return false;
      }

      // Consume bowls for the extraction
      comp.ConsumeBowls(amount);
      return true;
    }

    // Prefix for CompConvertToThing.OutputResource - check and consume bowls for Feeder
    public static void OutputResource_Prefix(ThingComp __instance, int amount)
    {
      // Only apply to Nutrient Paste Feeder
      if (__instance.parent?.def?.defName != "VNPE_NutrientPasteFeeder")
        return;

      CompBowlStorage comp = __instance.parent.TryGetComp<CompBowlStorage>();
      if (comp != null && amount > 0)
      {
        // Consume bowls for the meals being output
        int bowlsToConsume = Math.Min(amount, comp.BowlsInStorage());
        if (bowlsToConsume > 0)
        {
          comp.ConsumeBowls(bowlsToConsume);
        }
      }
    }
  }
}
