using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dishes;

[HarmonyPatch(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew))]
public static class Bill_PawnAllowedToStartAnew_Patch
{
  [HarmonyPostfix]
  public static void Postfix(Bill __instance, ref bool __result)
  {
    if (!__result)
      return;

    if (__instance.billStack?.billGiver is not Building_WorkTable workTable)
      return;

    // Buildings without bowl storage are never gated by this mod.
    CompBowlStorage comp = workTable.TryGetComp<CompBowlStorage>();
    if (comp == null)
      return;

    if (!comp.HasBowlForRecipe(__instance.recipe))
    {
      // Without this the bill is skipped silently and the player gets no
      // feedback at all when they try to prioritize cooking.
      JobFailReason.Is("Dishes_Message_NoBowlsLoaded".Translate(), null);
      __result = false;
    }
  }
}
