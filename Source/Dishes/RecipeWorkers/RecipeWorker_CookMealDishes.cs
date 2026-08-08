using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Dishes
{
  public class RecipeWorker_CookMealDishes : RecipeWorker
  {
    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
      base.Notify_IterationCompleted(billDoer, ingredients);

      // Get the workstation from the pawn's current job
      Building_WorkTable workTable =
        billDoer.CurJob?.GetTarget(Verse.AI.TargetIndex.A).Thing as Building_WorkTable;
      if (workTable == null)
        return;

      CompBowlStorage comp = workTable.TryGetComp<CompBowlStorage>();
      comp?.CookedRecipe(recipe);
    }
  }
}
