using DebugMod.Helpers;
using DebugMod.SaveStates;
using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    // Save coroutines so they can be forcibly stopped
    #region coroutine hooks

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Invulnerable))]
    [HarmonyPostfix]
    private static void OnInvulnerable(HeroController __instance, IEnumerator __result)
    {
        DebugMod.CurrentInvulnCoro = __result;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDead))]
    [HarmonyPostfix]
    private static void OnPlayerDead(IEnumerator __result)
    {
        DebugMod.CurrentPlayerDeadCoro = __result;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Die))]
    [HarmonyPostfix]
    private static void OnDie(IEnumerator __result)
    {
        DebugMod.CurrentDieCoro = __result;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.HazardRespawn))]
    [HarmonyPostfix]
    private static IEnumerator OnHazardRespawn(IEnumerator __result, HeroController __instance)
    {
        // Simply calling StopCoroutine() doesn't seem to work, but luckily this mess does
        IEnumerator Routine()
        {
            bool savestated = false;

            void SavestateHook(SaveState _)
            {
                savestated = true;
            }

            SaveState.BeforeLoad += SavestateHook;

            try
            {
                while (__result.MoveNext())
                {
                    if (savestated)
                    {
                        HeroController.instance.cState.hazardRespawning = false;
                        HeroController.instance.rb2d.interpolation = RigidbodyInterpolation2D.Interpolate;
                        HeroController.instance.FinishedEnteringScene(setHazardMarker: false);
                        yield break;
                    }
                    yield return __result.Current;
                }
            }
            finally
            {
                SaveState.BeforeLoad -= SavestateHook;
            }
        }

        return Routine();
    }

    #endregion

    #region SceneWatcher

    [HarmonyPatch(typeof(CustomSceneManager), nameof(CustomSceneManager.Start))]
    [HarmonyPostfix]
    private static void OnCustomSceneManagerStart(CustomSceneManager __instance)
    {
        SceneWatcher.OnSceneStart(__instance.gameObject.scene);
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.UpdateSceneName))]
    [HarmonyPrefix]
    public static bool UpdateSceneNameOverride(GameManager __instance)
    {
        if (SceneWatcher.LoadedSceneInfo.activeInfo != null)
        {
            string activeScene = SceneWatcher.LoadedSceneInfo.activeInfo.activeSceneWhenLoaded;

            if (activeScene != __instance.sceneName)
            {
                __instance.lastSceneName = __instance.sceneName;
            }
            __instance.sceneName = activeScene;
            __instance.rawSceneName = activeScene;
            __instance.sceneNameHash = activeScene.GetHashCode();

            return false;
        }

        return true;
    }

    #endregion

    // Prevents savestates loaded while in water from warping to the wrong point.
    [HarmonyPatch(typeof(HeroWaterController), nameof(HeroWaterController.TumbleOut))]
    [HarmonyPrefix]
    private static bool HeroWaterController_TumbleOut_Prefix(HeroWaterController __instance)
    {
        if (SaveState.loadingSavestate == null) return true;

        Polyfills.HeroWaterController_ExitedWater(__instance);
        return false;
    }

    // Bring back dream gate transitions >:(
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.FindEntryPoint))]
    [HarmonyPrefix]
    private static bool FindEntryPoint(GameManager __instance, ref Vector2? __result, string entryPointName)
    {
        if (entryPointName == "dreamGate" && !__instance.RespawningHero)
        {
            // She can still be where she was in the previous scene
            SaveState.loadingSavestate?.PositionHero();
            __result = HeroController.instance.gameObject.transform.position;
            return false;
        }

        return true;
    }

    // Prevent objects in the previous scene overwriting scene data when unloading
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SaveLevelState))]
    [HarmonyPrefix]
    private static bool SaveLevelState()
    {
        return SaveState.loadingSavestate == null;
    }

    // Fixes issue where the inventory FSM can unfreeze time while the game is still paused
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SetIsInventoryOpen))]
    [HarmonyPrefix]
    private static bool SetIsInventoryOpen(bool value)
    {
        if (!value && !PlayerData.instance.isInventoryOpen && GameManager.instance.isPaused)
        {
            return false;
        }

        return true;
    }

    // Allow roomspecifics to start an enemy arena at a specific wave
    [HarmonyPatch(typeof(BattleScene), nameof(BattleScene.DoStartBattle), MethodType.Enumerator)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DoStartBattle(IEnumerable<CodeInstruction> instructions)
    {
        CodeMatcher matcher = new(instructions);

        // StartWave(0) -> StartWave(currentWave)
        matcher.MatchForward(false,
            new CodeMatch(OpCodes.Ldc_I4_0),
            new CodeMatch(OpCodes.Call, typeof(BattleScene).GetMethod(nameof(BattleScene.StartWave))));
        matcher.RemoveInstruction();
        matcher.InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldloc_1),
            new CodeInstruction(OpCodes.Ldfld, typeof(BattleScene).GetField(nameof(BattleScene.currentWave))));

        return matcher.InstructionEnumeration();
    }
}