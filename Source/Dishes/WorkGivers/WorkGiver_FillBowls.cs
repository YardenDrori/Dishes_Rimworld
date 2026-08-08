using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Dishes
{
  public class WorkGiver_FillBowls : WorkGiver_Scanner
  {
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForUndefined();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
      MapComponent_StoveTracker stoveTracker = pawn.Map.GetComponent<MapComponent_StoveTracker>();
      if (stoveTracker != null)
      {
        foreach (Building stove in stoveTracker.AllStoves)
        {
          yield return stove;
        }
      }
      else
      {
        Log.Error("[Dishes] Failed to find MapComponent_StoveTracker");
        yield break;
      }
    }

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
      CompBowlStorage comp = t.TryGetComp<CompBowlStorage>();
      if (comp == null)
      {
        Log.Error($"[Dishes] No CompBowlStorage in {t.def.defName}");
        JobFailReason.IsSilent();
        return false;
      }
      if (!comp.IsNeedRefuel() && !forced)
      {
        JobFailReason.IsSilent();
        return false;
      }
      if (comp.CapacityRemaining() <= 0)
      {
        JobFailReason.Is("Already full");
        return false;
      }
      if (!pawn.CanReserve(t, 1, -1, null, forced))
      {
        return false;
      }
      if (pawn.Map.designationManager.DesignationOn(t, DesignationDefOf.Deconstruct) != null)
      {
        return false;
      }
      if (t.IsBurning())
      {
        return false;
      }

      ThingDef dishType = null;
      Building stove = t as Building;
      if (stove == null)
      {
        Log.Error($"[Dishes] {t.def.defName} is not a Building it is a {t.GetType()}");
        return false;
      }
      dishType = comp.DishType;

      if (FindBowl(pawn, dishType) == null)
      {
        JobFailReason.Is("Dishes_Message_NoBowlsInStorage".Translate(), null);
        return false;
      }
      return true;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
      CompBowlStorage comp = t.TryGetComp<CompBowlStorage>();
      if (comp == null)
      {
        Log.Error($"[Dishes] No CompBowlStorage in {t.def.defName}");
        return null;
      }

      ThingDef dishType = null;
      Building stove = t as Building;
      if (stove == null)
      {
        Log.Error($"[Dishes] {t.def.defName} is not a Building");
        return null;
      }
      dishType = comp.DishType;

      Thing thing = FindBowl(pawn, dishType);
      return JobMaker.MakeJob(JobDefOf_Dishes.Dishes_FillBowl, t, thing);
    }

    private Thing FindBowl(Pawn pawn, ThingDef dishType)
    {
      Predicate<Thing> validator = (Thing x) =>
        (!x.IsForbidden(pawn) && pawn.CanReserve(x)) ? true : false;
      return GenClosest.ClosestThingReachable(
        pawn.Position,
        pawn.Map,
        ThingRequest.ForDef(dishType),
        PathEndMode.ClosestTouch,
        TraverseParms.For(pawn),
        9999f,
        validator
      );
    }
  }
}
