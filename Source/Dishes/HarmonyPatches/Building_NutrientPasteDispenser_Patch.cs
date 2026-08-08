using HarmonyLib;
using RimWorld;
using Verse;

namespace Dishes
{
  [HarmonyPatch(typeof(Building_NutrientPasteDispenser), nameof(Building_NutrientPasteDispenser.HasEnoughFeedstockInHoppers))]
  public static class HasEnoughFeedstockInHoppers_Patch
  {
    [HarmonyPostfix]
    public static void Postfix(Building_NutrientPasteDispenser __instance, ref bool __result)
    {
      if (!__result)
        return;

      CompBowlStorage comp = __instance.TryGetComp<CompBowlStorage>();
      if (comp != null && comp.BowlsInStorage() <= 0)
        __result = false;
    }
  }

  [HarmonyPatch(typeof(Building_NutrientPasteDispenser), "TryDispenseFood")]
  public static class TryDispenseFood_Patch
  {
    [HarmonyPostfix]
    public static void Postfix(Building_NutrientPasteDispenser __instance, Thing __result)
    {
      if (__result == null)
        return;

      CompBowlStorage comp = __instance.TryGetComp<CompBowlStorage>();
      comp?.ConsumeBowls(__result.stackCount);
    }
  }
}
