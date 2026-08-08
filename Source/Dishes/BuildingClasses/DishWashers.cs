using RimWorld;

namespace Dishes
{
  public class DishWashers : Building_WorkTable, IBillGiver
  {
    private float waterPerWash = 2f;

    bool IBillGiver.CurrentlyUsableForBills()
    {
      bool baseUsable = base.CurrentlyUsableForBills();
      if (!baseUsable)
      {
        return baseUsable;
      }
      if (!Dishes.Compatibility.DubsBadHygieneCompat.HasWaterAvailable(this, waterPerWash))
      {
        return false;
      }
      return true;
    }
  }
}
