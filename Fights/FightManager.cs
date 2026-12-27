using DebugMod.SaveStates;
using DebugMod.UI.CommandPalette;
using GlobalEnums;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DebugMod.Fights;

/// <summary>
/// Runs fights as savestates which are generated from the state of the game before the first one, and never written to disk
/// </summary>
public static class FightManager
{
    private const string SESSION_MARK_KEY = "FightSession";

    /// <summary>The fight the player can restart or return from, null if there is none</summary>
    public static Fight Current => session?.Fight;

    /// <summary>Whether the player is in the arena of the current fight</summary>
    public static bool InArena => Current != null && DebugMod.GetSceneName() == Current.Scene;

    /// <summary>Whether the player has to stay in the arena. The place they return to can be in the same room</summary>
    internal static bool ExitsClosed => InArena && latestLoad != session.ReturnState;

    private static FightSession session;
    private static SaveState latestLoad;
    private static FightSessionMark latestMark;

    // Runs after the latest savestate load or scene change
    private static Coroutine finishLoad;

    // At most one, which restarts the fight by itself after a victory, a defeat or an ending.
    // If the player has chosen to get a menu instead, this opens it and lasts until it is closed
    private static Coroutine pendingRestart;
    private static bool pendingAfterVictory;

    // Only read from the settings when a load begins, so that changing it during one can't affect that load
    private static bool includeWaves;

    // Missing from savestates, so these are brought back separately to undo what earlier fights did to them.
    // Accessed by name since they may not exist on every patch
    private static readonly string[] returnFields =
    [
        nameof(PlayerData.scenesVisited),
        nameof(PlayerData.scenesMapped),
        nameof(PlayerData.scenesEncounteredBench),
        nameof(PlayerData.scenesEncounteredCocoon),
        nameof(PlayerData.DiscoveredLocations),
        nameof(PlayerData.IsCurrentCrestTemp),
        nameof(PlayerData.ToolLiquidsOverride)
    ];

    static FightManager()
    {
        SaveState.OnSave += OnSave;
        SaveState.BeforeLoad += OnBeforeLoad;
        SaveState.AfterLoad += OnAfterLoad;
    }

    #region operations

    public static void Start(Fight fight)
    {
        if (!IsInGame()) return;

        // However many fights are started in a row, they all return to where the player was before the first one
        FightSession previous = session;
        FightSession next = previous == null ? CreateSession(fight) : SwitchFight(previous, fight);
        if (next == null) return;

        session = next;
        SaveStateManager.LoadState(next.FightState);

        if (SaveState.loadingSavestate != next.FightState)
        {
            // The load was refused, and the reason has already been logged
            session = previous;
            return;
        }

        bool withWaves = includeWaves && fight is BossFight { SkipWaves: not null };
        DebugMod.LogConsole($"Starting fight: {fight.Name}{(withWaves ? " (with enemy waves)" : "")}");
    }

    public static void Restart()
    {
        if (IsInGame() && HasSession())
        {
            SaveStateManager.LoadState(session.FightState);
        }
    }

    public static void Return()
    {
        if (IsInGame() && HasSession())
        {
            SaveStateManager.LoadState(session.ReturnState);
        }
    }

    internal static void Reset()
    {
        StopFinishLoad();
        StopAutoRestart();
        session = null;
        latestLoad = null;
        latestMark = null;
    }

    internal static bool OwnsState(SaveState state) =>
        session != null && (state == session.FightState || state == session.ReturnState);

    private static bool IsInGame()
    {
        if (HeroController.SilentInstance) return true;

        DebugMod.LogConsole("Fights are only available while a save file is loaded");
        return false;
    }

    private static bool HasSession()
    {
        if (Current != null) return true;

        DebugMod.LogConsole("No fight has been started");
        return false;
    }

    #endregion

    #region automatic restart

    /// <summary>
    /// Called when Hornet is about to die, possibly on every frame until the fight restarts or the menu opens.
    /// Returns true if the death must not happen, since it would be written to the savefile.
    /// </summary>
    internal static bool PreventDeath()
    {
        SaveState loading = SaveState.loadingSavestate;
        if (loading != null)
        {
            // Loading brings the health back, so there is nothing else to do
            return OwnsState(loading) || (loading == latestLoad && latestMark != null);
        }

        if (!InArena) return false;

        if (ScheduleRestart(new WaitForSecondsRealtime(0.3f)))
        {
            DebugMod.LogConsole($"Lethal damage prevented{(DebugMod.settings.MenuAfterFight ? "" : ", restarting fight")}");
        }

        return true;
    }

    private static void OnVictory()
    {
        // In scaled time, so that pausing or freezing the game holds it
        if (ScheduleRestart(new WaitForSeconds(Current.Victory.RestartDelay), afterVictory: true))
        {
            DebugMod.LogConsole($"Fight won{(DebugMod.settings.MenuAfterFight ? "" : ", restarting")}");
        }
    }

    /// <summary>
    /// Restarts the fight or opens the menu after a delay, or on the next frame if that is null. Returns false if that
    /// is already pending or the menu is open. After a victory the delay is the longest, so it is replaced by any other.
    /// </summary>
    private static bool ScheduleRestart(object delay, bool afterVictory = false)
    {
        if (pendingRestart != null && (afterVictory || !pendingAfterVictory)) return false;

        StopPendingRestart();
        pendingAfterVictory = afterVictory;
        pendingRestart = DebugMod.instance.StartCoroutine(RestartAfter(delay));
        return true;
    }

    private static IEnumerator RestartAfter(object delay)
    {
        yield return delay;

        float inventoryTime = 0f;
        while (CanRestart())
        {
            // Loading would be refused until then, and log that every time
            bool mustWait = HeroController.instance.cState.transitioning;

            // These read the same buttons as the menu. Dialogues and popups do too, but are left alone:
            // while the game is frozen they hardly get any further, and the load that follows undoes it
            if (DebugMod.settings.MenuAfterFight)
            {
                if (GameManager.instance.isPaused || CommandPaletteController.IsOpen)
                {
                    mustWait = true;
                }
                else if (PlayerData.instance.isInventoryOpen && inventoryTime < 1f)
                {
                    // Given up after a while, as the flag could be wrong
                    inventoryTime += Time.unscaledDeltaTime;
                    EventRegister.SendEvent("INVENTORY CANCEL");
                    mustWait = true;
                }
            }

            if (!mustWait) break;
            yield return null;
        }

        if (CanRestart() && DebugMod.settings.MenuAfterFight && FightMenu.Open())
        {
            // The menu must not be replaced by another restart
            pendingAfterVictory = false;

            // Loads close the menu and stop this. But the arena can also be left without one, like by quitting
            while (FightMenu.IsOpen && CanRestart() && !HeroController.instance.cState.transitioning)
            {
                yield return null;
            }

            FightMenu.Close();
            pendingRestart = null;
            yield break;
        }

        // Cleared before the load, which would otherwise stop this coroutine while it is running
        pendingRestart = null;

        if (CanRestart())
        {
            SaveStateManager.LoadState(session.FightState);
        }

        // Checked even if the load lockout is overridden, as this must not interrupt a load the player has started.
        // Hornet can be gone before the arena is, when the player quits
        static bool CanRestart() => InArena && SaveState.loadingSavestate == null && HeroController.SilentInstance;
    }

    private static void StopPendingRestart()
    {
        if (pendingRestart != null)
        {
            DebugMod.instance.StopCoroutine(pendingRestart);
            pendingRestart = null;
        }

        FightMenu.Close();
    }

    private static void StopAutoRestart()
    {
        FightVictoryWatcher.Stop();
        StopPendingRestart();
    }

    #endregion

    #region events

    /// <summary>
    /// Called before every scene change. The game saves after an ending, so when one is about to start
    /// in the arena of the current fight, this returns true to cancel the scene change, and restarts the fight
    /// or opens the menu instead.
    /// </summary>
    internal static bool PreventEnding(string scene)
    {
        // Outside of the arena, the ending is not part of the fight
        if (scene?.StartsWith("Cinematic_Ending") != true || !InArena) return false;

        // The player can already be restarting or returning
        if (SaveState.loadingSavestate == null && ScheduleRestart(null))
        {
            DebugMod.LogConsole($"Fight won, {(DebugMod.settings.MenuAfterFight ? "skipping" : "restarting instead of playing")} the ending");
        }

        return true;
    }

    /// <summary>Called before every scene change which is not cancelled</summary>
    internal static void OnSceneTransition()
    {
        // FinishLoad() handles savestates, and must not be stopped before it has ended the session after a return
        if (session == null || SaveState.loadingSavestate != null || latestLoad == session.ReturnState) return;

        StopFinishLoad();
        StopAutoRestart();
        finishLoad = DebugMod.instance.StartCoroutine(FinishSceneTransition());
    }

    private static IEnumerator FinishSceneTransition()
    {
        // The scene change only begins after this has been called
        yield return null;
        yield return new WaitUntil(() => !GameManager.instance.isLoading);

        // The player has come back to the arena
        if (InArena && SaveState.loadingSavestate == null) FightVictoryWatcher.Start(Current, OnVictory);
    }

    private static void OnSave(SaveState state)
    {
        if (session == null) return;

        state.data.customData[SESSION_MARK_KEY] = JsonConvert.SerializeObject(new FightSessionMark
        {
            ReturnId = session.ReturnId,
            Fight = session.Fight.Name,
            CrestTemp = PlayerData.instance.IsCurrentCrestTemp
        });
    }

    /// <summary>Gets the mark of a savestate which was made during the current session, null for all others</summary>
    private static FightSessionMark GetSessionMark(SaveState state)
    {
        if (state.data.customData?.TryGetValue(SESSION_MARK_KEY, out string json) != true) return null;

        FightSessionMark mark = JsonConvert.DeserializeObject<FightSessionMark>(json);
        return mark.ReturnId == session.ReturnId ? mark : null;
    }

    private static void OnBeforeLoad(SaveState state)
    {
        if (session == null) return;

        StopFinishLoad();
        StopAutoRestart();
        latestLoad = state;
        latestMark = GetSessionMark(state);
        includeWaves = DebugMod.settings.BossWaves;

        FightReset.BeforeLoad();

        if (OwnsState(state))
        {
            RestoreReturnValues(state);
        }
        else if (latestMark != null)
        {
            // This has to match the crest in the state, or the next save would replace that with the previous crest
            PlayerData.instance.IsCurrentCrestTemp = latestMark.CrestTemp;
        }
    }

    private static void OnAfterLoad(SaveState state)
    {
        // With the load lockout overridden, a later load can replace this one before it gets here
        if (session == null || state != latestLoad) return;

        if (!OwnsState(state))
        {
            // The session is not changed any earlier, so that the player can still return if the load fails
            if (latestMark == null)
            {
                // Returning would throw away the progress made after this load
                Reset();
                DebugMod.LogConsole("Another savestate was loaded, can no longer return from the fight");
                return;
            }

            if (session.Fight.Name != latestMark.Fight)
            {
                session = SwitchFight(session, BossFightList.All.Concat<Fight>(ArenaFightList.All).First(fight => fight.Name == latestMark.Fight));
            }
        }

        StopFinishLoad();
        finishLoad = DebugMod.instance.StartCoroutine(FinishLoad(state));
    }

    private static IEnumerator FinishLoad(SaveState state)
    {
        // The event is raised while boss scenes can still be loading
        yield return new WaitUntil(() => SaveState.loadingSavestate == null && !GameManager.instance.isLoading);

        FightReset.AfterLoad();

        if (state == session.ReturnState)
        {
            bool crestTemp = PlayerData.instance.IsCurrentCrestTemp;

            // Again, since a scene which was already loading can have marked itself as visited after the first time
            RestoreReturnValues(state);

            // If a memory or a save changed the crest during this load, the restored flag does not belong to the new one
            if (PlayerData.instance.CurrentCrestID != state.data.savedPd.CurrentCrestID)
            {
                PlayerData.instance.IsCurrentCrestTemp = crestTemp;
            }

            // Not any earlier, so that the player can try again if the load fails
            Reset();
            yield break;
        }

        // Savestates which were made during the fight continue it as it was
        bool isNewFight = state == session.FightState;
        if (isNewFight) RefillHero();

        if (InArena)
        {
            ApplyHazardRespawnTriggers();
            FightVictoryWatcher.Start(Current, OnVictory);
        }

        if (!isNewFight) yield break;

        // These can wait for the player, so they have to come last
        IEnumerator[] routines = [Current.AfterLoad?.Invoke(), includeWaves ? null : (Current as BossFight)?.SkipWaves?.Invoke()];
        foreach (IEnumerator routine in routines)
        {
            // Not yielded as a whole, since a nested coroutine could outlive this one when it is stopped
            while (routine != null && routine.MoveNext())
            {
                yield return routine.Current;
            }
        }
    }

    /// <summary>
    /// Hornet respawns where the savestate put her after falling into a hazard, even if the room has a better place for that.
    /// Fourth Chorus destroys the platform at the start of the fight, and she would fall into the lava again.
    /// </summary>
    private static void ApplyHazardRespawnTriggers()
    {
        Vector2 heroPos = HeroController.instance.transform.position;

        foreach (HazardRespawnTrigger trigger in Object.FindObjectsByType<HazardRespawnTrigger>(FindObjectsSortMode.None))
        {
            if (trigger.respawnMarker && trigger.TryGetComponent(out Collider2D collider) && collider.OverlapPoint(heroPos))
            {
                PlayerData.instance.SetHazardRespawn(trigger.respawnMarker);
            }
        }
    }

    private static void RestoreReturnValues(SaveState state)
    {
        foreach (var (field, json) in session.ReturnValues)
        {
            // All tools are refilled for a fight
            bool isRefilled = state == session.FightState && field.Name == nameof(PlayerData.ToolLiquidsOverride);
            field.SetValue(PlayerData.instance, isRefilled ? null : JsonConvert.DeserializeObject(json, field.FieldType));
        }
    }

    private static void StopFinishLoad()
    {
        if (finishLoad != null)
        {
            DebugMod.instance.StopCoroutine(finishLoad);
            finishLoad = null;
        }
    }

    #endregion

    #region state creation

    /// <summary>Starts a session which returns to the current state of the game, null if that is not possible</summary>
    private static FightSession CreateSession(Fight fight)
    {
        HeroControllerStates cState = HeroController.instance.cState;

        // Checked even if the load lockout is overridden, as these would not be states worth returning to
        if (SaveState.loadingSavestate != null || cState.transitioning || cState.dead || cState.hazardDeath
            || !GameManager.instance.IsGameplayScene())
        {
            DebugMod.LogConsole("Cannot start a fight while loading, in a cutscene or dead");
            return null;
        }

        AwardQueuedAchievements();

        Dictionary<FieldInfo, string> returnValues = returnFields
            .Select(name => typeof(PlayerData).GetField(name))
            .Where(field => field != null)
            .ToDictionary(field => field, field => JsonConvert.SerializeObject(field.GetValue(PlayerData.instance)));

        SaveState returnState = SaveStateManager.SaveNewState();

        return new FightSession
        {
            Fight = fight,
            FightState = CreateFightState(fight, returnState),
            ReturnState = returnState,
            ReturnValues = returnValues,
            ReturnId = Guid.NewGuid().ToString()
        };
    }

    /// <summary>
    /// Unlocks what the player has already earned, but the game would only unlock at the next scene change.
    /// By then <see cref="Patches.AchievementPatches"/> blocks it, and the game clears the queues anyway.
    /// </summary>
    private static void AwardQueuedAchievements()
    {
        try
        {
            // Accessed by name for the same reason as the return fields
            MethodInfo award = typeof(GameManager).GetMethod(nameof(GameManager.AwardQueuedAchievements), Type.EmptyTypes);
            award?.Invoke(GameManager.instance, null);
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Error unlocking queued achievements: {e}");
        }
    }

    /// <summary>Creates a session for another fight, which returns to the same state</summary>
    private static FightSession SwitchFight(FightSession from, Fight fight)
    {
        return new FightSession
        {
            Fight = fight,
            FightState = CreateFightState(fight, from.ReturnState),
            ReturnState = from.ReturnState,
            ReturnValues = from.ReturnValues,
            ReturnId = from.ReturnId
        };
    }

    /// <summary>
    /// Creates the start of a fight from the state to return to, never from the current state of the game,
    /// so that nothing the player or an earlier fight has changed is carried over
    /// </summary>
    private static SaveState CreateFightState(Fight fight, SaveState origin)
    {
        SaveState.SaveStateData data = origin.data.DeepCopy();

        data.saveStateIdentifier = $"Fight: {fight.Name}";
        data.saveScene = fight.Scene;
        data.loadedScenes = [fight.Scene];
        data.loadedSceneActiveScenes = [fight.Scene];
        data.roomSpecificOptions = "";
        data.savePos = new Vector3(fight.Position.x, fight.Position.y, origin.data.savePos.z);
        data.facingRight = fight.FacingRight;
        data.facingLeft = !fight.FacingRight;
        data.isKinematized = false;
        data.isMaggoted = false;
        data.evoState = 0;
        data.fleaBrewTimer = 0f;
        data.toolAmountsOverride = null;

        // DeepCopy() shares these two with the original
        data.savedPd = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(data.savedPd));
        data.savedSd = JsonUtility.FromJson<SceneData>(JsonUtility.ToJson(data.savedSd));

        ResetScenes(data, [fight.Scene, .. fight.ExtraScenes]);
        foreach (string id in fight.Opened)
        {
            data.savedSd.persistentBools.SetValue(new PersistentItemData<bool> { SceneName = fight.Scene, ID = id, Value = true });
        }

        ResetHero(data.savedPd);
        ApplyFight(data.savedPd, fight);

        return new SaveState { data = data };
    }

    private static void ResetScenes(SaveState.SaveStateData data, HashSet<string> scenes)
    {
        foreach (string scene in scenes)
        {
            data.savedSd.persistentBools.scenes.Remove(scene);
            data.savedSd.persistentInts.scenes.Remove(scene);
        }

        data.semiPersistentBools = data.semiPersistentBools.Where(item => !scenes.Contains(item.SceneName)).ToArray();
        data.semiPersistentInts = data.semiPersistentInts.Where(item => !scenes.Contains(item.SceneName)).ToArray();
    }

    private static void ResetHero(PlayerData pd)
    {
        // Dying in a fight would otherwise end a Steel Soul file
        pd.permadeathMode = PermadeathModes.Off;

        // If this was saved in a memory, leaving it would bring back the health and silk from before the memory
        pd.HasStoredMemoryState = false;

        // An unclaimed cocoon limits silk to 9, and it could be in the arena
        pd.HeroCorpseScene = "";
        if (pd.silkMax > 9)
        {
            pd.IsSilkSpoolBroken = false;
        }

        pd.health = pd.maxHealthBase;
    }

    /// <summary>
    /// Refills silk and tools once a fight has loaded. Not part of the fight state, as the maximums depend on
    /// equipped tools and upgrades, which the game only checks for the current PlayerData.
    /// </summary>
    private static void RefillHero()
    {
        // The savestate refreshes the HUD after this
        PlayerData.instance.silk = PlayerData.instance.CurrentSilkMax;

        foreach (ToolItem tool in ToolItemManager.GetAllTools())
        {
            ToolItemsData.Data toolData = tool.SavedData;
            if (!toolData.IsUnlocked) continue;

            toolData.AmountLeft = ToolItemManager.GetToolStorageAmount(tool);
            tool.SavedData = toolData;

            AttackToolBinding? binding = ToolItemManager.GetAttackToolBinding(tool);
            if (binding.HasValue)
            {
                ToolItemManager.ReportBoundAttackToolUpdated(binding.Value);
            }
        }
    }

    private static void ApplyFight(PlayerData pd, Fight fight)
    {
        pd.blackThreadWorld = fight.Act3;
        if (fight.Act3)
        {
            // Otherwise the act 3 intro would still be queued
            pd.act3_wokeUp = true;
        }

        foreach (string flag in fight.SetTrue) SetFlag(pd, fight, flag, true);
        foreach (string flag in fight.SetFalse) SetFlag(pd, fight, flag, false);

        foreach (FightQuest quest in fight.Quests)
        {
            pd.QuestCompletionData.SetData(quest.Name, new QuestCompletionData.Completion
            {
                HasBeenSeen = true,
                IsAccepted = quest.State != FightQuestState.NotAccepted,
                IsCompleted = quest.State == FightQuestState.Completed,
                WasEverCompleted = quest.State == FightQuestState.Completed
            });
        }

        fight.Prepare?.Invoke(pd);
    }

    // PlayerData.SetBool() can write to the current PlayerData even when called on another instance
    private static void SetFlag(PlayerData pd, Fight fight, string name, bool value)
    {
        FieldInfo field = typeof(PlayerData).GetField(name);
        if (field?.FieldType != typeof(bool))
        {
            DebugMod.LogError($"Fight {fight.Name} uses an unknown PlayerData bool: {name}");
            return;
        }

        field.SetValue(pd, value);
    }

    #endregion
}