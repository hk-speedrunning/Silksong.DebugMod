using DebugMod.Helpers;
using DebugMod.MonoBehaviours;
using DebugMod.SaveStates;
using GlobalEnums;
using GlobalSettings;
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
    [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.TakeHealth))]
    [HarmonyPrefix]
    private static void PlayerData_TakeHealth(ref int amount)
    {
        int damage = DebugMod.infiniteHP ? 0 : amount;
        amount = damage;

        bool WillDie()
        {
            return PlayerData.instance.health + PlayerData.instance.healthBlue - damage <= 0;
        }

        if (DebugMod.settings.LoadSavestateOnDeath && WillDie() && SaveState.loadingSavestate == null && SaveStateManager.GetQuickState().IsSet())
        {
            DebugMod.LogConsole("Lethal damage prevented, savestate loading");
            DebugMod.instance.StartCoroutine(Routine());
            amount = 0;
            return;

            IEnumerator Routine()
            {
                yield return new WaitForSecondsRealtime(0.3f);
                SaveStateManager.LoadState(SaveStateManager.GetQuickState());
            }
        }
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeSilk), typeof(int), typeof(SilkSpool.SilkTakeSource))]
    [HarmonyPrefix]
    private static void TakeSilk(ref int amount)
    {
        if (DebugMod.infiniteSilk)
        {
            amount = 0;
        }
    }

    [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.nailDamage), MethodType.Getter)]
    [HarmonyPostfix]
    private static int Get_NailDamage(int nailDamage)
    {
        return nailDamage + DebugMod.extraNailDamage;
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
            SceneData.instance.persistentBools.scenes.Remove(DebugMod.saveLevelStateAction);
            SceneData.instance.persistentInts.scenes.Remove(DebugMod.saveLevelStateAction);
            SceneData.instance.geoRocks.scenes.Remove(DebugMod.saveLevelStateAction);

            DebugMod.saveLevelStateAction = null;
        }
    }
}