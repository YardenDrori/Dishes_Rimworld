using RimWorld;
using Verse;

namespace Dishes
{
  [DefOf]
  public static class JobDefOf_Dishes
  {
    public static JobDef Dishes_FillBowl;

    static JobDefOf_Dishes()
    {
      DefOfHelper.EnsureInitializedInCtor(typeof(JobDefOf_Dishes));
    }
  }
}
