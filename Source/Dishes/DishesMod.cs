using HarmonyLib;
using Verse;

namespace Dishes
{
  public class DishesMod : Mod
  {
    public DishesMod(ModContentPack content)
      : base(content)
    {
      Log.Message("[Dishes] Mod initializing...");

      var harmony = new Harmony("blacksparrow.dishes");
      harmony.PatchAll();

      // Apply VNPE compatibility patches if VNPE is loaded
      VNPE_Patches.ApplyPatches(harmony);

      Log.Message("[Dishes] Harmony patches applied successfully!");
    }
  }
}
