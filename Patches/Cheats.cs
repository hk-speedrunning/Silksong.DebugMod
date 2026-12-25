using DebugMod.BossFights;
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

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.DoSpecialDamage))]
    [HarmonyPrefix]
    private static bool HeroController_DoSpecialDamage()
    {
        return !DebugMod.Invincible;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.CanBeBarnacleGrabbed))]
    [HarmonyPrefix]
    private static bool HeroController_CanBeBarnacleGrabbed(ref bool __result)
    {
        // This function does not check for invincibility, unlike other types of grabs
        if (DebugMod.Invincible)
        {
            __result = false;
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(PlayMakerFSM), nameof(PlayMakerFSM.Start))]
    [HarmonyPrefix]
    private static void PlayMakerFSM_Start(PlayMakerFSM __instance)
    {
        // The Underworks saw block FSM is bugged and damages you even if you are invincible
        if (__instance.gameObject.name == "Hero Damager" && __instance.FsmName == "Multihitter")
        {
            CanHeroTakeDamage action = __instance.GetState("Start Hit?")?.Actions.OfType<CanHeroTakeDamage>().FirstOrDefault();
            if (action != null && action.canTakeDmgEvent.Name == "HIT" && action.cannotTakeDmgEvent.Name == "HIT")
            {
                action.cannotTakeDmgEvent = new FsmEvent("CANCEL");
            }
        }
    }

    // Prevents clipping through water when invincible, and prevent water-related issues with noclip
    [HarmonyPatch(typeof(SurfaceWaterRegion), nameof(SurfaceWaterRegion.OnTriggerEnter2D))]
    [HarmonyPrefix]
    private static bool OnTriggerEnter2D_Prefix(Collider2D collision)
    {
        if (DebugMod.noclip)
        {
            return false;
        }

        if (collision.gameObject.GetComponent<HeroController>() && DebugMod.Invincible)
        {
            PlayerData.instance.isInvincible = false;
        }

        return true;
    }

    [HarmonyPatch(typeof(SurfaceWaterRegion), nameof(SurfaceWaterRegion.OnTriggerEnter2D))]
    [HarmonyPostfix]
    private static void OnTriggerEnter2D_Postfix()
    {
        if (DebugMod.Invincible)
        {
            PlayerData.instance.isInvincible = true;
        }
    }

    // Bounce off lava when invincible so the player doesn't just fall through the map
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
    [HarmonyPrefix]
    private static bool HeroController_TakeDamage(GameObject go, HazardType hazardType)
    {
        if (DebugMod.Invincible)
        {
            PlayerData.instance.isInvincible = true;
        }

        if (DebugMod.Invincible && !DebugMod.noclip && hazardType == HazardType.LAVA && go.name.Contains("Lava Box"))
        {
            HeroController.instance.ShroomBounce();
            return false;
        }

        return true;
    }

    #endregion

    #region visual

    // Don't try to spawn new silk chunks if the HUD is disabled
    [HarmonyPatch(typeof(SilkSpool), nameof(SilkSpool.ChangeSilk))]
    [HarmonyPrefix]
    private static bool SilkSpool_ChangeSilk()
    {
        return GameCameras.instance.hudCanvasSlideOut.gameObject.activeInHierarchy;
    }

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
            if (PlayerData.instance.health + PlayerData.instance.healthBlue - damage > 0)
            {
                return false;
            }

            ToolItem fracturedMask = Gameplay.FracturedMaskTool;
            if (fracturedMask && fracturedMask.IsEquipped && fracturedMask.SavedData.AmountLeft > 0)
            {
                return false;
            }

            return true;
        }

        if (!WillDie()) return;

        if (BossFightManager.PreventDeath())
        {
            amount = 0;
            return;
        }

        if (DebugMod.settings.LoadSavestateOnDeath && SaveState.loadingSavestate == null && SaveStateManager.GetQuickState().IsSet())
        {
            DebugMod.LogConsole("Lethal damage prevented, savestate loading");
            DebugMod.instance.StartCoroutine(Routine());
            amount = 0;
            return;

            IEnumerator Routine()
            {
                yield return new WaitForSecondsRealtime(0.3f);

                // Otherwise a boss fight has been entered in the meantime
                if (!BossFightManager.InArena)
                {
                    SaveStateManager.LoadState(SaveStateManager.GetQuickState());
                }
            }
        }
    }

    // FSMs and the keybind to kill Hornet can get here without any lethal damage in TakeHealth()
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Die))]
    [HarmonyPrefix]
    private static bool HeroController_Die(ref IEnumerator __result)
    {
        if (!BossFightManager.PreventDeath()) return true;

        // Callers start this as a coroutine, so it can't be null
        __result = Enumerable.Empty<object>().GetEnumerator();
        return false;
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

    [HarmonyPatch(typeof(InventoryItemToolManager), nameof(InventoryItemToolManager.CanChangeEquips), [])]
    [HarmonyPrefix]
    private static bool InventoryItemToolManager_CanChangeEquips(ref bool __result)
    {
        if (DebugMod.freeEquip)
        {
            __result = true;
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SetIsInventoryOpen))]
    [HarmonyPrefix]
    private static void GameManager_SetIsInventoryOpen(bool value)
    {
        if (DebugMod.freeEquip && !value)
        {
            // Would normally be called by the inventory FSM,
            // but the action is skipped if atBench is false
            ToolItemManager.SendEquippedChangedEvent();
        }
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