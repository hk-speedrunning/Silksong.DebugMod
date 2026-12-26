using DebugMod.Fights;
using HarmonyLib;
using System.Collections;

namespace DebugMod.Patches;

/// <summary>
/// Keeps the game from reacting to the buttons that are used in the <see cref="FightMenu"/>,
/// as far as blocking the input of Hornet does not do that already
/// </summary>
[HarmonyPatch]
internal static class FightMenuPatches
{
    // Also called when a controller is disconnected
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PauseGameToggle))]
    [HarmonyPrefix]
    private static bool BlockPause(ref IEnumerator __result)
    {
        if (!FightMenu.IsOpen) return true;

        // Started as a coroutine, so it can't be null
        __result = DoNothing();
        return false;

        static IEnumerator DoNothing()
        {
            yield break;
        }
    }

    // An ending that was cancelled can leave the game in a cutscene, which any button would skip
    [HarmonyPatch(typeof(InputHandler), nameof(InputHandler.CutsceneInput))]
    [HarmonyPrefix]
    private static bool BlockCutsceneSkip() => !FightMenu.IsOpen;
}