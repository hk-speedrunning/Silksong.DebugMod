using System;
using System.Collections.Generic;

namespace DebugMod.BossFights;

/// <summary>
/// Undoes what a savestate load does not reset, so that nothing leaks from a boss fight into the next one or out of it.
/// Most changes are not in here, as they are already undone by the savestate or by the game when the scene changes.
/// </summary>
internal static class BossFightReset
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
    /// Called for every load that begins while there is a boss fight session.
    /// The old scene still exists, and the PlayerData has not been replaced yet.
    /// </summary>
    public static void BeforeLoad()
    {
        Try(ResetUnsavedFields);
        Try(DropQueuedSaves);
        Try(StopDamageOverTime);
        Try(ResetSalt);
        Try(ResetLavaBell);
        Try(ResetDeepPearl);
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
                DebugMod.LogError($"Failed to undo a change made by a boss fight ({step.Method.Name}): {e}");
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

    // Acid keeps hurting Hornet for a while after the hit
    private static void StopDamageOverTime()
    {
        HeroController.instance.tagDamageTaker.ClearTagDamage();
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

    // Some bosses hide it when they die. Does not show a HUD which was hidden with the keybind,
    // as its FSM ignores events while inactive
    private static void ShowHud()
    {
        GameCameras.instance.hudCanvasSlideOut.SendEvent("IN");
    }
}