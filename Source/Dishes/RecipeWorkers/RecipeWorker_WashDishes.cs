using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Dishes
{
  public class RecipeWorker_WashDishes : RecipeWorker
  {
    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
      Thing dishWasher = billDoer.jobs.curJob?.targetA.ToTargetInfo(billDoer.Map).Thing;

      if (dishWasher == null)
      {
        Log.Error($"[Dishes] building could not be found from bill (cryptic i know too bad)");
        return;
      }

      Building_WorkTable building = dishWasher as Building_WorkTable;
      if (building == null)
      {
        Log.Error($"[Dishes] dishwasher is not a Building_WorkTable: {dishWasher.def.defName}");
        return;
      }

      float waterPerWash = 2f;

      if (!Dishes.Compatibility.DubsBadHygieneCompat.TryConsumeWater(building, waterPerWash))
      {
        Log.Warning("[Dishes] Water consumption failed, aborting wash");
        return;
      }
    }
  }
}
