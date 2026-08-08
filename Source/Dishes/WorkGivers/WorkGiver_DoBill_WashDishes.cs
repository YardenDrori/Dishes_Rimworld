using RimWorld;
using Verse;
using Verse.AI;

namespace Dishes
{
  public class WorkGiver_DoBill_WashDishes : WorkGiver_DoBill
  {
    public override bool HasJobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
      // First check if vanilla says there's a job
      if (!base.HasJobOnThing(pawn, thing, forced))
      {
        return false;
      }

      // Check if water is available for industrial dishwashers
      Building_WorkTable dishwasher = thing as Building_WorkTable;
      if (dishwasher != null && dishwasher.def.defName == "Dishes_IndustrialDishWasher")
      {
        if (!Compatibility.DubsBadHygieneCompat.HasWaterAvailable(dishwasher, 2f))
        {
          JobFailReason.Is("No water available");
          return false;
        }
      }

      return true;
    }
  }
}
