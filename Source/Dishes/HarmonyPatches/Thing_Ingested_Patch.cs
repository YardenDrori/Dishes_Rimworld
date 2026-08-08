using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace Dishes
{
  [HarmonyPatch(typeof(Thing), "PostIngested")]
  public static class PostIngested_MakeBowl_Patch
  {
    private static ThingDef bowlDef = DefDatabase<ThingDef>.GetNamed("Dishes_PlateDirty");
    private static ThingDef cupDef = DefDatabase<ThingDef>.GetNamed("Dishes_CupDirty");

    [HarmonyPostfix]
    public static void Postfix(Thing __instance, Pawn ingester)
    {
      if (!ingester.IsColonist)
      {
        return;
      }
      if (__instance.def.HasModExtension<GiveBowlOnIngest>())
      {
        CreateDirtyDish(bowlDef, ingester);
      }
      else if (__instance.def.HasModExtension<GiveCupOnIngest>())
      {
        CreateDirtyDish(cupDef, ingester);
      }
    }

    private static void CreateDirtyDish(ThingDef dishDef, Pawn ingester)
    {
      Thing dish = ThingMaker.MakeThing(dishDef, null);
      dish.stackCount = 1;

      // Check if pawn is in a caravan
      Caravan caravan = ingester.GetCaravan();
      if (caravan != null)
      {
        // Add directly to caravan inventory
        CaravanInventoryUtility.GiveThing(caravan, dish);
        return;
      }

      // Pawn is on a map - use normal placement logic
      if (ingester.Map != null)
      {
        GenPlace.TryPlaceThing(dish, ingester.Position, ingester.Map, ThingPlaceMode.Direct);

        Verse.AI.Job haulJob = Verse.AI.HaulAIUtility.HaulToStorageJob(ingester, dish, true);

        if (haulJob != null)
        {
          haulJob.count = dish.stackCount;
          haulJob.targetA = dish;

          ingester.jobs.jobQueue.EnqueueFirst(haulJob);
        }
      }
      else
      {
        Log.Warning(
          $"[Dishes] Pawn {ingester.LabelShort} ate food but has no map or caravan. Dirty dish lost."
        );
      }
    }
  }
}
