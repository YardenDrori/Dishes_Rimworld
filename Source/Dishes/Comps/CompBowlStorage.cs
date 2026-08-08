using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Dishes
{
  public class CompProperties_BowlStorage : CompProperties
  {
    public int capacity = 10;
    public ThingDef dishType;

    public CompProperties_BowlStorage()
    {
      this.compClass = typeof(CompBowlStorage);
    }
  }

  public class CompBowlStorage : ThingComp, IThingHolder
  {
    private CompProperties_BowlStorage Props => (CompProperties_BowlStorage)props;
    private ThingOwner<Thing> bowls;
    private MapComponent_StoveTracker stoveTracker = null;
    private int bowlThreshold;

    public ThingDef DishType => Props.dishType;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
      stoveTracker = parent.Map?.GetComponent<MapComponent_StoveTracker>();
      bowlThreshold = Props.capacity * 0.3 > 4 ? (int)(Props.capacity * 0.3) : 4;
      if (stoveTracker != null)
      {
        stoveTracker.AddStove(parent);
      }
      else
      {
        Log.Error($"[Dishes] No MapComponent_StoveTracker found");
      }

      if (bowls == null)
      {
        bowls = new ThingOwner<Thing>(this);
      }
      base.PostSpawnSetup(respawningAfterLoad);
    }

    public override void PostExposeData()
    {
      base.PostExposeData();
      Scribe_Deep.Look(ref bowls, "bowls", this);
    }

    public override string CompInspectStringExtra()
    {
      if (bowls == null)
        return null;
      int count = bowls.Sum(thing => thing.stackCount);
      string text = $"Dishes: {count}/{Props.capacity}";
      if (count <= 0)
        text += $" ({"Dishes_Message_NoBowlsLoaded".Translate()})";
      return text;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
      base.PostDestroy(mode, previousMap);
      if (bowls != null && bowls.Sum(thing => thing.stackCount) > 0)
      {
        bowls.TryDropAll(parent.Position, previousMap, ThingPlaceMode.Near);
      }
      if (stoveTracker != null)
      {
        stoveTracker.RemoveStove(parent);
      }
      else
      {
        Log.Error($"[Dishes] No MapComponent_StoveTracker found");
      }
    }

    /// <summary>
    /// The clean dish a product needs when eaten, or null if it needs none.
    /// </summary>
    private static ThingDef RequiredDishFor(ThingDef product)
    {
      if (product == null)
        return null;
      if (product.HasModExtension<GiveBowlOnIngest>())
        return DefDatabase<ThingDef>.GetNamedSilentFail("Dishes_PlateClean");
      if (product.HasModExtension<GiveCupOnIngest>())
        return DefDatabase<ThingDef>.GetNamedSilentFail("Dishes_CupClean");
      return null;
    }

    /// <summary>
    /// True when this recipe consumes the kind of dish this building stocks.
    /// A plate-stocking stove ignores cup recipes and vice versa.
    /// </summary>
    private bool RecipeUsesOurDish(RecipeDef recipe)
    {
      if (recipe == null || recipe.products.NullOrEmpty())
        return false;
      ThingDef required = RequiredDishFor(recipe.products[0].thingDef);
      return required != null && required == DishType;
    }

    /// <summary>
    /// How many dishes one iteration of this recipe uses up.
    /// </summary>
    private static int DishesNeededFor(RecipeDef recipe)
    {
      // VCE soups report a product count of 1 but yield 10 servings.
      if (
        recipe.defName == "VCE_CookSoupSimple"
        || recipe.defName == "VCE_CookSoupFine"
        || recipe.defName == "VCE_CookSoupLavish"
        || recipe.defName == "VCE_CookSoupGourmet"
      )
      {
        return 10;
      }
      return recipe.products[0].count;
    }

    public bool HasBowlForRecipe(RecipeDef recipe)
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return false;
      }
      if (!RecipeUsesOurDish(recipe))
      {
        return true;
      }
      return bowls.Sum(thing => thing.stackCount) >= DishesNeededFor(recipe);
    }

    public int BowlsInStorage()
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return 0;
      }
      return bowls.Sum(thing => thing.stackCount);
    }

    public int CapacityRemaining()
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return 0;
      }
      return Props.capacity - bowls.Sum(thing => thing.stackCount);
    }

    public bool IsNeedRefuel()
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return false;
      }
      return (bowls.Sum(thing => thing.stackCount) <= bowlThreshold);
    }

    public void AddBowls(Thing bowlsToAdd)
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return;
      }
      if (bowls.Sum(thing => thing.stackCount) + bowlsToAdd.stackCount > Props.capacity)
      {
        Log.Error($"[Dishes] Attempted to add more bowls than availble capacity");
        return;
      }
      int bowlsAdded = bowls.TryAddOrTransfer(bowlsToAdd, bowlsToAdd.stackCount, true);
      if (bowlsAdded != bowlsToAdd.stackCount)
      {
        Log.Error(
          $"[Dishes] Failed to add sufficient bowls to ThingOwner attempted to add {bowlsToAdd.stackCount} but added {bowlsAdded}"
        );
        bowls.TryDropAll(parent.Position, parent.Map, ThingPlaceMode.Direct);
      }
    }

    public void ConsumeBowls(int count)
    {
      if (bowls == null)
      {
        Log.Error($"[Dishes] no ThingHolder");
        return;
      }
      if (bowls.Sum(thing => thing.stackCount) - count < 0)
      {
        Log.Error($"[Dishes] Attempt at removing bowls resulted in negative number");
        return;
      }

      int remaining = count;
      while (remaining > 0 && bowls.Count > 0)
      {
        Thing bowl = bowls[0];
        if (bowl.stackCount <= remaining)
        {
          // Remove the entire stack
          remaining -= bowl.stackCount;
          bowls.RemoveAt(0);
        }
        else
        {
          // Split the stack - reduce stackCount
          bowl.stackCount -= remaining;
          remaining = 0;
        }
      }
    }

    public void CookedRecipe(RecipeDef recipe)
    {
      if (!RecipeUsesOurDish(recipe))
        return;

      ConsumeBowls(DishesNeededFor(recipe));
    }

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
      ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
    }

    public ThingOwner GetDirectlyHeldThings()
    {
      return bowls;
    }
  }
}
