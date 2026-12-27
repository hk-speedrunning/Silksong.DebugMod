using DebugMod.Fights;
using HarmonyLib;
using UnityEngine;

namespace DebugMod.Patches;

/// <summary>
/// Closes the exits of the room during a fight, see <see cref="FightExits"/>
/// </summary>
[HarmonyPatch]
internal static class FightExitPatches
{
    [HarmonyPatch(typeof(TransitionPoint), nameof(TransitionPoint.TryDoTransition))]
    [HarmonyPrefix]
    private static bool BlockExit(TransitionPoint __instance, Collider2D heroCollider) => !FightExits.Block(__instance, heroCollider);

    // Doors can't be used without the prompt
    [HarmonyPatch(typeof(InteractableBase), nameof(InteractableBase.ShowInteraction))]
    [HarmonyPrefix]
    private static bool HideDoorPrompt(InteractableBase __instance) => !(FightManager.ExitsClosed && __instance is TransitionPoint);
}
