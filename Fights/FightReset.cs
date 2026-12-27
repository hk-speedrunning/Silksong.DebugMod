using GlobalEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DebugMod.Fights;

/// <summary>
/// Undoes what a savestate load does not reset, so that nothing leaks from a fight into the next one or out of it.
/// Most changes are not in here, as they are already undone by the savestate or by the game when the scene changes.
/// </summary>
internal static class FightReset
{
    // Missing from savestates, with their values outside of fights. Accessed by name since they may not exist on every patch
    private static readonly (string Name, object Value)[] unsavedFields =
    [
        (nameof(PlayerData.tempRespawnScene), null),
        (nameof(PlayerData.tempRespawnMarker), null),
        (nameof(PlayerData.tempRespawnType), -1),
        (nameof(PlayerData.nonLethalRespawnScene), null),
        (nameof(PlayerData.nonLethalRespawnMarker), null),
        (nameof(PlayerData.nonLethalRespawnType), -1),
        (nameof(PlayerData.ToolLiquidsOverride), null),
        (nameof(PlayerData.UnlockSilkFinalCutscene), false)
    ];

    private static readonly HashSet<string> failedSteps = [];

    /// <summary>
    /// Called for every load that begins while there is a fight session.
    /// The old scene still exists, and the PlayerData has not been replaced yet.
    /// </summary>
    public static void BeforeLoad()
    {
        Try(ResetUnsavedFields);
        Try(DropQueuedSaves);
        Try(RecycleObjects);
        Try(StopDamageOverTime);
        Try(StopSilkAcid);
        Try(LeaveMaggotWater);
        Try(EndTimedStatuses);
        Try(ResetSalt);
        Try(ResetLavaBell);
        Try(ResetDeepPearl);
        Try(ResetLuckyDice);
        Try(ResetTauntEffects);
        Try(ShowHud);
        Try(FinalBosses.CleanUp);
    }

    /// <summary>
    /// Called once a load that belongs to the session has finished. Savestates made during a fight continue it,
    /// so this must not change anything they store.
    /// </summary>
    public static void AfterLoad()
    {
        Try(ResetFinalCutscene);
    }

    /// <summary>
    /// Every step is its own method, as one that uses a member which does not exist on this patch can't be called at all.
    /// The others still have to run, and so does the load.
    /// </summary>
    private static void Try(Action step)
    {
        try
        {
            step();
        }
        catch (Exception e)
        {
            // It would probably fail on every load
            if (failedSteps.Add(step.Method.Name))
            {
                DebugMod.LogError($"Failed to undo a change made by a fight ({step.Method.Name}): {e}");
            }
        }
    }

    private static void ResetUnsavedFields()
    {
        foreach (var (name, value) in unsavedFields)
        {
            SetField(name, value);
        }
    }

    // The ending of Grand Mother Silk still reacts to the bind button during the load, and can set this again.
    // Hornet would not be able to gain silk in the next fight
    private static void ResetFinalCutscene()
    {
        SetField(nameof(PlayerData.UnlockSilkFinalCutscene), false);
    }

    private static void SetField(string name, object value)
    {
        typeof(PlayerData).GetField(name)?.SetValue(PlayerData.instance, value);
    }

    // The game waits for popups or dialogues to end before it saves, which can be during the next fight.
    // Nothing is lost if this was queued before the first fight, since returning brings back that progress
    private static void DropQueuedSaves()
    {
        GameManager.instance.isSaveGameQueued = false;
        GameManager.instance.isAutoSaveQueued = false;
    }

    // Everything from the object pool, such as projectiles, summons and effects. They are not part of the scene, and only
    // some of them disappear when it changes. Cogflies would even be replaced with lifeless copies in the new arena.
    // Messages and the HUD use the same pool, but are on the UI layer
    private static void RecycleObjects()
    {
        // She would be disabled together with a platform she stands on
        HeroController.instance.SetHeroParent(null);

        foreach (GameObject obj in ObjectPool.instance.spawnedObjects.Keys.ToArray())
        {
            if (obj && !obj.transform.parent && obj.layer != (int)PhysLayers.UI)
            {
                ObjectPool.Recycle(obj);
            }
        }
    }

    // Acid keeps hurting Hornet for a while after the hit
    private static void StopDamageOverTime()
    {
        HeroController.instance.tagDamageTaker.ClearTagDamage();
    }

    // Acid and void also keep taking silk after the hit. These effects are attached to Hornet, so loading does not end them
    private static void StopSilkAcid()
    {
        foreach (SilkAcidRegion region in HeroController.instance.GetComponentsInChildren<SilkAcidRegion>())
        {
            region.gameObject.SetActive(false);
        }
    }

    // The water only undoes this when Hornet gets out of it, not when it is unloaded
    private static void LeaveMaggotWater()
    {
        StatusVignette.RemoveStatus(StatusVignette.StatusTypes.InMaggotRegion);
        SilkSpool.Instance.RemoveUsing(SilkSpool.SilkUsingFlags.Maggot);
    }

    // Ink on the screen and burns
    private static void EndTimedStatuses()
    {
        foreach (StatusVignette.TempStatusTypes status in Enum.GetValues(typeof(StatusVignette.TempStatusTypes)))
        {
            // Skips the rest of the time, the same way binding removes ink
            StatusVignette.AddTempStatusTimeOffset(status, 1000f);
        }
    }

    // Otherwise only goes down when landing or walking
    private static void ResetSalt()
    {
        HeroController.instance.ResetSaltEffect();
    }

    // Used shields stay used through a load. The game brings them back with time or hits, or when Hornet respawns
    private static void ResetLavaBell()
    {
        HeroController.instance.ResetLavaBell();
    }

    private static void ResetDeepPearl()
    {
        // Prevents the effect of a recharged pearl, which would be seen at the start of the next fight
        HeroController.instance.DeepPearlRechargeHitsLeft = 0;
        HeroController.instance.ResetDeepPearl();
    }

    // Every hit without a shield makes the next one more likely
    private static void ResetLuckyDice()
    {
        HeroController.instance.luckyDiceShieldedHits = 0;
    }

    // The damage bonus after a taunt
    private static void ResetTauntEffects()
    {
        HeroController.instance.ResetTauntEffects();
    }

    // Some bosses hide it when they die. Does not show a HUD which was hidden with the keybind,
    // as its FSM ignores events while inactive
    private static void ShowHud()
    {
        GameCameras.instance.hudCanvasSlideOut.SendEvent("IN");
    }
}