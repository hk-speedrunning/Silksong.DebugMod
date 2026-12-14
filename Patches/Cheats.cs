using DebugMod.Helpers;
using DebugMod.MonoBehaviours;
using DebugMod.SaveStates;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    #region invincibility

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
    [HarmonyPrefix]
    private static void HeroController_TakeDamage()
    {
        if (DebugMod.Invincible)
        {
            PlayerData.instance.isInvincible = true;
        }
    }

    #endregion

    #region visual

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.HazardRespawn))]
    [HarmonyPostfix]
    private static void GameManager_HazardRespawn()
    {
        if (VisualMaskHelper.vignetteDisabled)
        {
            VisualMaskHelper.DelayInvoke(3, () => VisualMaskHelper.DisableVignette(false));
        }
    }

    #endregion

    // Infinite health and savestate on death
    private static int OnTakeHealth(int amount)
    {
        int damage = DebugMod.infiniteHP ? 0 : amount;

        bool WillDie()
        {
            return PlayerData.instance.health + PlayerData.instance.healthBlue - damage <= 0;
        }

        if (DebugMod.settings.LoadSavestateOnDeath && WillDie() && SaveState.loadingSavestate == null && SaveStateManager.GetQuickState().IsSet())
        {
            DebugMod.LogConsole("Lethal damage prevented, savestate loading");
            GameManager.instance.StartCoroutine(Routine());
            return 0;

            IEnumerator Routine()
            {
                yield return new WaitForSecondsRealtime(0.3f);
                SaveStateManager.LoadState(SaveStateManager.GetQuickState());
            }
        }

        return damage;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeMP))]
    [HarmonyPrefix]
    private static void TakeSoul(ref int amount)
    {
        if (DebugMod.infiniteSoul)
        {
            amount = 0;
        }
    }

    private static int OnGetPlayerInt(string name, int orig)
    {
        return name == nameof(PlayerData.nailDamage) ? orig + DebugMod.extraNailDamage : orig;
    }

    // On later patches (at least <=1.0.30000) TimeManager.UpdateTimeScale checks for IsCheatsEnabled;
    // we replace with our own method to shortcut this check when necessary.
    [HarmonyILManipulator]
    [HarmonyPatch(typeof(TimeManager), nameof(TimeManager.UpdateTimeScale))]
    public static void UpdateTimeScaleILHook(ILContext il)
    {
        ILCursor cursor = new(il);
        if (!cursor.TryGotoNext(inst =>
                inst.OpCode == OpCodes.Call
                && ((MethodReference)inst.Operand).FullName.Contains("CheatManager::get_IsCheatsEnabled")
            ))
        {
            DebugMod.LogDebug("Cheats check not present; skipping UpdateTimeScale patch");
            return;
        }

        cursor.Remove();
        cursor.EmitDelegate(() => TimeScale.IsUsingSpedUpTime || CheatManager.IsCheatsEnabled);
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SaveLevelState))]
    [HarmonyPrefix]
    private static bool GameManager_SaveLevelState_Prefix()
    {
        if (DebugMod.saveLevelStateAction == "block")
        {
            DebugMod.saveLevelStateAction = null;
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SaveLevelState))]
    [HarmonyPostfix]
    private static void GameManager_SaveLevelState_Postfix()
    {
        if (DebugMod.saveLevelStateAction != null && DebugMod.saveLevelStateAction != "block")
        {
            SceneData.instance.persistentBoolItems.RemoveAll(data => data.sceneName == DebugMod.saveLevelStateAction);
            SceneData.instance.persistentIntItems.RemoveAll(data => data.sceneName == DebugMod.saveLevelStateAction);
            SceneData.instance.geoRocks.RemoveAll(data => data.sceneName == DebugMod.saveLevelStateAction);

            DebugMod.saveLevelStateAction = null;
        }
    }
}