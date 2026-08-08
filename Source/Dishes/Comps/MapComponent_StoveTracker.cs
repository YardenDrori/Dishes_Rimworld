using System.Collections.Generic;
using Verse;

namespace Dishes;

public class MapComponent_StoveTracker : MapComponent
{
  private HashSet<Building> allStoves = new HashSet<Building>();

  private Building IsValidType(Thing thingToVerify)
  {
    Building stove = thingToVerify as Building;
    if (stove == null)
    {
      Log.Error(
        $"[Dishes] attempted to add a Thing ({thingToVerify.def.defName}) to MapComponent_StoveTracker which does not have nor inherit the Building thihgClass"
      );
      return null;
    }
    return stove;
  }

  public void AddStove(Thing thingToAdd)
  {
    Building stove = IsValidType(thingToAdd);
    if (stove != null)
    {
      allStoves.Add(stove);
    }
  }

  public void RemoveStove(Thing thingToRemove)
  {
    Building stove = IsValidType(thingToRemove);
    if (stove != null)
    {
      allStoves.Remove(stove);
    }
  }

  public HashSet<Building> AllStoves => allStoves;

  public MapComponent_StoveTracker(Map map)
    : base(map) { }
}
