using DebugMod.Helpers;
using DebugMod.Hitbox;
using DebugMod.MonoBehaviours;
using GlobalEnums;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using USceneManager = UnityEngine.SceneManagement.SceneManager;

namespace DebugMod.SaveStates;

/// <summary>
/// Handles struct SaveStateData and individual SaveState operations
/// </summary>
public class SaveState
{
    // Some mods (ItemChanger) check type to detect vanilla scene loads.
    private class DebugModSaveStateSceneLoadInfo : GameManager.SceneLoadInfo { }

    //used to stop double loads
    public static SaveState loadingSavestate { get; private set; }

    private static SaveState latestLoad;

    // Accessed by name since it may not exist on every patch
    private static readonly FieldInfo pauseCapturedHeroBodyField = typeof(GameManager)
        .GetField(nameof(GameManager.pauseCapturedHeroBody), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    public static bool LoadDuped { get; set; }

    public static event Action<SaveState> OnSave;
    public static event Action<SaveState> BeforeLoad;
    public static event Action<SaveState> AfterLoad;

    [Serializable]
    public class SaveStateData
    {
        public string saveStateIdentifier;
        public string saveScene;
        public PlayerData savedPd;
        public SceneData savedSd;
        public SceneData.SerializableBoolData[] semiPersistentBools;
        public SceneData.SerializableIntData[] semiPersistentInts;
        public Vector3 savePos;
        public bool facingLeft; // for backwards compatibility
        public bool facingRight;
        public bool isKinematized;
        public int evoState;
        public bool isMaggoted;
        public float fleaBrewTimer;
        public List<string> toolAmountsOverride;
        public string[] loadedScenes;
        public string[] loadedSceneActiveScenes;
        public string roomSpecificOptions;
        [SerializeField] private List<string> customDataList;
        [NonSerialized] public Dictionary<string, string> customData;

        internal SaveStateData() { }

        internal SaveStateData(SaveStateData _data)
        {
            saveStateIdentifier = _data.saveStateIdentifier;
            saveScene = _data.saveScene;

            savedPd = _data.savedPd;
            savedSd = _data.savedSd;
            savePos = _data.savePos;
            facingLeft = _data.facingLeft;
            facingRight = _data.facingRight;
            isKinematized = _data.isKinematized;
            evoState = _data.evoState;
            isMaggoted = _data.isMaggoted;
            fleaBrewTimer = _data.fleaBrewTimer;
            roomSpecificOptions = _data.roomSpecificOptions;

            if (_data.toolAmountsOverride is not null)
            {
                toolAmountsOverride = new List<string>(_data.toolAmountsOverride);
            }

            if (_data.semiPersistentBools is not null)
            {
                semiPersistentBools = new SceneData.SerializableBoolData[_data.semiPersistentBools.Length];
                Array.Copy(_data.semiPersistentBools, semiPersistentBools, _data.semiPersistentBools.Length);
            }

            if (_data.semiPersistentInts is not null)
            {
                semiPersistentInts = new SceneData.SerializableIntData[_data.semiPersistentInts.Length];
                Array.Copy(_data.semiPersistentInts, semiPersistentInts, _data.semiPersistentInts.Length);
            }

            if (_data.loadedScenes is not null)
            {
                loadedScenes = new string[_data.loadedScenes.Length];
                Array.Copy(_data.loadedScenes, loadedScenes, _data.loadedScenes.Length);
            }
            else
            {
                loadedScenes = new[] { saveScene };
            }

            loadedSceneActiveScenes = new string[loadedScenes.Length];
            if (_data.loadedSceneActiveScenes is not null)
            {
                Array.Copy(_data.loadedSceneActiveScenes, loadedSceneActiveScenes, loadedSceneActiveScenes.Length);
            }
            else
            {
                for (int i = 0; i < loadedScenes.Length; i++)
                {
                    loadedSceneActiveScenes[i] = loadedScenes[i];
                }
            }

            if (_data.customData != null)
            {
                customData = new Dictionary<string, string>(_data.customData);
            }
        }

        public void BeforeSerialize()
        {
            customData ??= [];
            customDataList = [];

            foreach (var kvp in customData)
            {
                customDataList.Add($"{kvp.Key}:::{kvp.Value}");
            }
        }

        public void AfterDeserialize()
        {
            customDataList ??= [];
            customData = [];

            foreach (string item in customDataList)
            {
                int splitIndex = item.IndexOf(":::", StringComparison.Ordinal);
                if (splitIndex > 0)
                {
                    string key = item[..splitIndex];
                    string value = item[(splitIndex + 3)..];
                    customData[key] = value;
                }
            }
        }

        public SaveStateData DeepCopy()
        {
            return new SaveStateData(this);
        }
    }

    [SerializeField]
    public SaveStateData data;

    internal SaveState()
    {
        data = new SaveStateData();
    }

    #region saving
    public bool Save()
    {
        //save level state before savestates so levers and dead enemies persist properly
        GameManager.instance.SaveLevelState();
        data.saveScene = GameManager.instance.GetSceneNameString();
        data.saveStateIdentifier = $"{data.saveScene}-{DateTime.Now:H:mm_d-MMM}";

        //implementation so room specifics can be automatically saved
        try
        {
            data.roomSpecificOptions = RoomSpecific.SaveRoomSpecific(data.saveScene);
        }
        catch (Exception e)
        {
            DebugMod.LogError(e.Message);
        }

        data.savedPd = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(PlayerData.instance));
        data.savedSd = JsonUtility.FromJson<SceneData>(JsonUtility.ToJson(SceneData.instance));
        data.semiPersistentBools = SaveSemiPersistent(SceneData.instance.persistentBools);
        data.semiPersistentInts = SaveSemiPersistent(SceneData.instance.persistentInts);
        data.savePos = HeroController.instance.gameObject.transform.position;
        data.facingLeft = !HeroController.instance.cState.facingRight;
        data.facingRight = HeroController.instance.cState.facingRight;
        data.isKinematized = HeroController.instance.GetComponent<Rigidbody2D>().bodyType == RigidbodyType2D.Kinematic;
        data.evoState = HeroController.instance.hunterUpgState.CurrentMeterHits;
        data.isMaggoted = HeroController.instance.cState.isMaggoted;
        data.fleaBrewTimer = Mathf.Max(HeroController.instance.quickeningTimeLeft, 0f);

        if (PlayerData.instance.toolAmountsOverride != null)
        {
            // Unity seems to refuse to serialize all sensible ways of storing this
            data.toolAmountsOverride = [];
            foreach (var kvp in PlayerData.instance.toolAmountsOverride)
            {
                data.toolAmountsOverride.Add($"{kvp.Key}:{kvp.Value}");
            }
        }

        var scenes = SceneWatcher.LoadedScenes;
        data.loadedScenes = scenes.Select(s => s.name).ToArray();
        data.loadedSceneActiveScenes = scenes.Select(s => s.activeSceneWhenLoaded).ToArray();

        data.customData = [];

        OnSave?.Invoke(this);

        DebugMod.LogConsole("Created savestate");
        return true;
    }

    private static TContainer[] SaveSemiPersistent<TValue, TContainer>(SceneData.PersistentItemDataCollection<TValue, TContainer> collection)
        where TContainer : SceneData.SerializableItemData<TValue>, new()
    {
        List<TContainer> list = [];

        foreach (Dictionary<string, PersistentItemData<TValue>> scene in collection.scenes.Values)
        {
            foreach (PersistentItemData<TValue> item in scene.Values)
            {
                if (item.IsSemiPersistent)
                {
                    TContainer container = new()
                    {
                        SceneName = item.SceneName,
                        ID = item.ID,
                        Value = item.Value,
                        Mutator = item.Mutator,
                    };
                    list.Add(container);
                }
            }
        }

        return list.ToArray();
    }
    #endregion

    #region loading
    public IEnumerator Load()
    {
        if (!IsSet())
        {
            DebugMod.LogError("Attempted to load unset savestate");
            yield break;
        }

        // Second check is probably not necessary since it's already checked at the call sites the frame before,
        // but might as well be defensive and rule out any frame-perfect nonsense
        if (loadingSavestate != null && !DebugMod.overrideLoadLockout)
        {
            DebugMod.LogConsole($"Attempted to load savestate in {data.saveScene} while another is already loading, cancelling");
            yield break;
        }

        DebugMod.LogDebug($"Loading savestate: {data.saveStateIdentifier}");

        System.Diagnostics.Stopwatch loadingStateTimer = new();
        loadingStateTimer.Start();

        loadingSavestate = this;
        latestLoad = this;
        Vector3 previousPos = HeroController.instance.transform.position;
        string previousScene = GameManager.instance.GetSceneNameString();

        IEnumerator enumerator = LoadImpl();
        while (true)
        {
            try
            {
                if (!enumerator.MoveNext())
                {
                    break;
                }
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error loading savestate: {e}");
                DebugMod.LogConsole("Critical error loading savestate, please create a bug report");

                // Hopefully enough to work around most errors and keep the game playable
                TimeScale.Frozen = false;
                loadingSavestate = null;

                yield break;
            }

            yield return enumerator.Current;
        }

        loadingSavestate = null;

        // In the same room, both the player and the room itself can bring her back to where she was
        if (previousScene != data.saveScene)
        {
            // Runs on Hornet, so that it ends with her if the player quits
            HeroController.instance.StartCoroutine(CheckHeroPosition(previousPos));
        }

        loadingStateTimer.Stop();
        TimeSpan loadingStateTime = loadingStateTimer.Elapsed;
        DebugMod.LogConsole("Loaded savestate in " + loadingStateTime.ToString(@"ss\.fff") + "s");

        yield return new WaitUntil(() => GameCameras.instance.hudCanvasSlideOut.gameObject);
        yield return null; // Not all HUD elements are ready immediately, wait one more frame
        HUDFixes();

        // Fix bench interactions
        foreach (RestBench bench in Object.FindObjectsByType<RestBench>(FindObjectsSortMode.None))
        {
            if (!bench.GetComponent<HeroController>()) // Why, Team Cherry?
            {
                bench.gameObject.SetActive(false);
                bench.gameObject.SetActive(true);
            }
        }

        // Fixes spawning into surface water (can't do this any earlier since you would get forced out)
        foreach (SurfaceWaterRegion water in Object.FindObjectsByType<SurfaceWaterRegion>(FindObjectsSortMode.None))
        {
            if (Physics2D.IsTouching(HeroController.instance.GetComponent<Collider2D>(), water.GetComponent<Collider2D>()))
            {
                yield return new WaitUntil(() => GameManager.instance.sceneLoad == null);
                PositionHero();
                HeroController.instance.GetComponent<BoxCollider2D>().enabled = false;
                HeroController.instance.GetComponent<BoxCollider2D>().enabled = true;
                break;
            }
        }
    }

    private IEnumerator LoadImpl()
    {
        //prevents silly things from happening
        TimeScale.Frozen = true;
        Time.fixedDeltaTime = 0.02f;

        BeforeLoad?.Invoke(this);

        // Dupe loading only works with safe loading enabled, so force it on if asked by extension to dupe.
        var loadSafely = DebugMod.settings.SafeSaveStateLoading || LoadDuped
            || data.saveScene == "Bone_East_08"; // Also, this scene is just evil

        //called here because this needs to be done here
        #region glitchfixes
        //TODO: Cleaner way to do this? Also get it to actually work
        if (DebugMod.CurrentInvulnCoro != null)
            HeroController.instance.StopCoroutine(DebugMod.CurrentInvulnCoro);
        if (HeroController.instance.hazardRespawnRoutine != null)
            HeroController.instance.StopCoroutine(HeroController.instance.hazardRespawnRoutine);

        if (DebugMod.CurrentDieCoro != null)
            HeroController.instance.StopCoroutine(DebugMod.CurrentDieCoro);
        if (DebugMod.CurrentPlayerDeadCoro != null)
            HeroController.instance.StopCoroutine(DebugMod.CurrentPlayerDeadCoro);
        bool abortDeath = HeroController.instance.cState.dead;
        if (abortDeath)
        {
            HeroController.instance.cState.dead = false;
            HeroController.instance.cState.isFrostDeath = false;
        }
        DebugMod.CurrentInvulnCoro = null;
        DebugMod.CurrentDieCoro = null;
        DebugMod.CurrentPlayerDeadCoro = null;
        HeroController.instance.hazardRespawnRoutine = null;
        HeroController.instance.hazardInvulnRoutine = null;

        //fixes knockback storage
        HeroController.instance.CancelDamageRecoil();

        //ends hazard respawn animation
        var invPulse = HeroController.instance.GetComponent<InvulnerablePulse>();
        invPulse.StopInvulnerablePulse();

        // Reset problematic cstates
        HeroController.instance.cState.hazardDeath = false;

        EventRegister.SendEvent("HAZARD RESPAWN RESET");
        #endregion

        // Close inventory and dialogue
        EventRegister.SendEvent("INVENTORY CANCEL");
        DialogueBox.EndConversation();
        DialogueBox.HideInstant();
        if (DialogueYesNoBox._instance.pane.isActiveAndEnabled) DialogueYesNoBox.ForceClose();
        if (QuestYesNoBox._instance.pane.isActiveAndEnabled) QuestYesNoBox.ForceClose();

        // Force end cutscenes to fix audio
        foreach (CinematicPlayer cinematicPlayer in Object.FindObjectsByType<CinematicPlayer>(FindObjectsSortMode.None))
        {
            if (cinematicPlayer.videoType == CinematicPlayer.VideoType.InGameVideo)
            {
                cinematicPlayer.actCard = null;
                yield return cinematicPlayer.FinishInGameVideo();
            }
        }

        // Fast-forwards mist void-out (would cause audio to break if normal preload fix was used instead)
        foreach (SceneTransitionZoneBase zone in Object.FindObjectsByType<SceneTransitionZoneBase>(FindObjectsSortMode.None))
        {
            if (zone.respawnRoutine != null)
            {
                zone.StopCoroutine(zone.respawnRoutine);
                GameManager.instance.BeginSceneTransition
                (
                    new DebugModSaveStateSceneLoadInfo
                    {
                        SceneName = zone.TargetScene,
                        EntryGateName = zone.TargetGate,
                        EntryDelay = 0f,
                        PreventCameraFadeOut = true,
                        WaitForSceneTransitionCameraFade = false,
                        Visualization = GameManager.SceneLoadVisualizations.Default,
                        AlwaysUnloadUnusedAssets = loadSafely
                    }
                );
                yield return new WaitUntil(() => !GameManager.instance.isLoading);
            }
        }

        EventRegister.SendEvent("REST AREA MUSIC STOP");
        ToolItemManager.SetIsInCutscene(false);
        CameraBlurPlane.Spacing = 0f;
        CameraBlurPlane.Vibrancy = 0f;
        CameraBlurPlane.MaskLerp = 0f;
        ScreenFaderUtils.Fade(ScreenFaderUtils.GetColour(), Color.clear, 0f);

        // Fix slopes
        foreach (SlideSurface surface in Object.FindObjectsByType<SlideSurface>(FindObjectsSortMode.None))
        {
            if (surface.isHeroAttached)
            {
                surface.Detach(false);
            }
        }

        // Prevent silk spool regen from continuing after (or during!) the load.
        HeroController.instance.ResetSilkRegen();
        HeroController.instance.ClearSpoolMossChunks();

        // Unparents player object and fixes interpolation
        HeroController.instance.ElevatorReset();

        // If another scene load operation is in progress, loading the scene will hang
        yield return ScenePreloader.ForceEndPendingOperations();
        // CustomSceneManager.Start fails to run if the scene is immediately unloaded. Leaves the scene dark on next respawn.
        // Without this wait, on the next respawn the scene stays black.
        if (abortDeath && ScenePreloader._forceEndedOperations.Count > 0)
            yield return null;
        foreach (ScenePreloader.SceneLoadOp op in ScenePreloader._forceEndedOperations)
        {
            yield return Addressables.UnloadSceneAsync(op.Operation);
        }
        ScenePreloader._forceEndedOperations.Clear();

        string previousScene = GameManager.instance.GetSceneNameString();

        GameManager.instance.entryGateName = "dreamGate";
        GameManager.instance.startedOnThisScene = true;

        if (loadSafely)
        {
            string dummyScene = "Demo Start";
            Addressables.LoadSceneAsync($"Scenes/{dummyScene}");
            yield return new WaitUntil(() => USceneManager.GetActiveScene().name == dummyScene);
        }

        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data.savedSd), SceneData.instance);
        GameManager.instance.ResetSemiPersistentItems();
        RestoreSemiPersistent(data.semiPersistentBools, SceneData.instance.persistentBools);
        RestoreSemiPersistent(data.semiPersistentInts, SceneData.instance.persistentInts);

        StaticVariableList.ClearSceneTransitions(); // Clears cached data like quest board contents
        GameManager.ReportUnload(previousScene); // Clears object pools in case the same scene is reloaded

        yield return null;

        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data.savedPd), PlayerData.instance);
        PlayerData.instance.ResetCutsceneBools(); // These fields are NonSerialized so aren't overwritten

        if (data.toolAmountsOverride?.Count > 0) 
        {
            PlayerData.instance.toolAmountsOverride = [];
            foreach (string item in data.toolAmountsOverride)
            {
                string[] parts = item.Split(':');
                PlayerData.instance.toolAmountsOverride[parts[0]] = int.Parse(parts[1]);
            }
        }
        else
        {
            PlayerData.instance.toolAmountsOverride = null;
        }

        SceneWatcher.LoadedSceneInfo[] sceneData = data
            .loadedScenes
            .Zip(data.loadedSceneActiveScenes, (name, gameplay) => new SceneWatcher.LoadedSceneInfo(name, gameplay))
            .ToArray();

        sceneData[0].LoadHook();

        GameManager.instance.BeginSceneTransition
        (
            new DebugModSaveStateSceneLoadInfo
            {
                SceneName = data.saveScene,
                HeroLeaveDirection = GatePosition.unknown,
                EntryGateName = "dreamGate",
                EntryDelay = 0f,
                PreventCameraFadeOut = true,
                WaitForSceneTransitionCameraFade = false,
                Visualization = GameManager.SceneLoadVisualizations.Default,
                AlwaysUnloadUnusedAssets = loadSafely
            }
        );

        yield return new WaitUntil(() => USceneManager.GetActiveScene().name == data.saveScene);

        if (LoadDuped)
        {
            yield return new WaitUntil(() => GameManager.instance.IsInSceneTransition == false);
            for (int i = 1; i < sceneData.Length; i++)
            {
                while (SceneManager.loadedSceneCount > i)
                {
                    // When we load a scene with a corresponding boss scene, we get more scenes than we expected. Unload the additional scenes.
                    DebugMod.LogDebug($"{SceneManager.loadedSceneCount} scenes loaded, expected {i} ({SceneWatcher.LoadedScenes.Join(lsi => $"{lsi.name}")})");
                    if (SceneWatcher.LoadedScenes[i].name == sceneData[i].name)
                    {
                        DebugMod.LogDebug($"Extra scene matches state, skipping load {i} ({sceneData[i].name})");
                        i++;
                        continue;
                    }
                    var unloadOp = SceneManager.UnloadSceneAsync((Scene)SceneWatcher.LoadedScenes[i].sceneObject!);
                    yield return unloadOp;
                }
                if (i >= sceneData.Length) { continue; } // Ensure we skip final load

                SceneWatcher.LoadedSceneInfo.activeInfo = sceneData[i];
                DebugMod.LogDebug($"Loading  scene {i}: {sceneData[i].name}");
                var loadOp = Addressables.LoadSceneAsync($"Scenes/{sceneData[i].name}", LoadSceneMode.Additive);
                yield return loadOp;
                SceneWatcher.LoadedSceneInfo.activeInfo = null;
                GameManager.instance.RefreshTilemapInfo(sceneData[i].name);
                GameManager.instance.cameraCtrl.SceneInit();
            }

            GameManager.instance.BeginScene();
        }

        HeroController.instance.CharmUpdate();

        // invalidates caches
        QuestManager.IncrementVersion();
        CollectableItemManager.IncrementVersion();

        PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
        PlayMakerFSM.BroadcastEvent("TOOL EQUIPS CHANGED");
        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
        EventRegister.SendEvent("END FOLLOWERS INSTANT");

        if (loadSafely)
        {
            // Probably just being paranoid?
            yield return null;
        }

        PositionHero();
        HeroController.instance.transitionState = HeroTransitionState.WAITING_TO_TRANSITION;
        if (data.isKinematized) HeroController.instance.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        if (data.facingLeft) HeroController.instance.FaceLeft();
        else if (data.facingRight) HeroController.instance.FaceRight();

        try
        {
            GameManager.instance.cameraCtrl.PositionToHeroInstant(false);
            GameManager.instance.cameraCtrl.isGameplayScene = true;
            GameManager.instance.UpdateUIStateFromGameState();
        }
        catch (NullReferenceException) { } // This can fail for mysterious reasons if loading out of a cutscene, but it isn't crucial

        if (LoadDuped && DebugMod.settings.ShowHitBoxes > 0)
        {
            int cs = DebugMod.settings.ShowHitBoxes;
            DebugMod.settings.ShowHitBoxes = 0;
            yield return new WaitUntil(() => HitboxViewer.State == 0);
            DebugMod.settings.ShowHitBoxes = cs;
        }

        // Reset various things that could be out of place depending on when the load started
        HeroController.instance.SetLockStates(HeroLockStates.None);
        HeroController.instance.GetComponent<MeshRenderer>().enabled = true;
        DebugMod.RefHeroCollider.enabled = !DebugMod.heroColliderDisabled;
        DebugMod.RefHeroCollider.excludeLayers &= ~0x100; // Re-enable Terrain layer (HWC.SwimBegin())
        HeroBox.Inactive = DebugMod.heroColliderDisabled;
        HeroController.instance.gameObject.layer = (int)PhysLayers.PLAYER;
        HeroController.instance.FinishedEnteringScene();

        RoomSpecific.BackwardsCompat(data.saveScene, ref data.roomSpecificOptions);

        if (!string.IsNullOrEmpty(data.roomSpecificOptions))
        {
            DebugMod.LogConsole("Performing room specific option " + data.roomSpecificOptions);
            yield return RoomSpecific.DoRoomSpecific(data.saveScene, data.roomSpecificOptions);
        }

        yield return RoomSpecific.DoGenericFixes(data.saveScene);

        //removes things like bench storage no clip float etc
        SaveStateGlitchFixes();

        AfterLoad?.Invoke(this);

        yield return new WaitUntil(() => !GameManager.instance.isLoading);

        // For redundancy
        PositionHero();

        //pause fixes from homothety
        if (GameManager.instance.isPaused)
        {
            GameManager.instance.FadeSceneIn();
            GameManager.instance.isPaused = false;
            GameCameras.instance.ResumeCameraShake();
            if (HeroController.SilentInstance != null)
            {
                HeroController.instance.UnPause();
            }

            MenuButtonList.ClearAllLastSelected();
            TimeManager.TimeScale = 1f;
        }

        //set timescale back
        TimeScale.Frozen = false;
    }

    /// <summary>
    /// Moves Hornet to the saved position, and prevents that she is moved back to where she was before the load.
    /// The game stores the position of her body when it is paused or the inventory opens, and restores it when either
    /// ends. Loading ends a pause without that, so it would only happen afterwards, once the load closes the inventory.
    /// Her body might also stay behind if only the transform is moved, but that has not been confirmed.
    /// </summary>
    internal void PositionHero()
    {
        Transform hero = HeroController.instance.transform;
        Rigidbody2D rb2d = HeroController.instance.GetComponent<Rigidbody2D>();

        // Turned off in between, so that it forgets the old position
        RigidbodyInterpolation2D interpolation = rb2d.interpolation;
        rb2d.interpolation = RigidbodyInterpolation2D.None;
        hero.position = data.savePos;
        rb2d.position = data.savePos;
        Physics2D.SyncTransforms();
        rb2d.interpolation = interpolation;

        pauseCapturedHeroBodyField?.SetValue(GameManager.instance, false);

        DebugMod.noclipPos = hero.position;
    }

    // Only looks for the position from before the load, as the room itself can have moved her anywhere else
    private IEnumerator CheckHeroPosition(Vector3 previousPos)
    {
        // Long enough for the inventory to close, see PositionHero()
        float endTime = Time.realtimeSinceStartup + 0.5f;

        do
        {
            // Where Hornet really is only shows once physics has run
            yield return new WaitForFixedUpdate();

            // Another load has begun
            if (latestLoad != this) yield break;

            Vector2 heroPos = HeroController.instance.GetComponent<Rigidbody2D>().position;
            if (Vector2.Distance(heroPos, previousPos) < 2f && Vector2.Distance(heroPos, data.savePos) >= 5f)
            {
                DebugMod.LogError($"Hornet is at {heroPos} after loading a savestate at {data.savePos}, and was at {previousPos} before");

                PositionHero();
                HeroController.instance.SetHazardRespawn(data.savePos, HeroController.instance.cState.facingRight);
                GameManager.instance.cameraCtrl.PositionToHero(false);
                yield break;
            }
        }
        while (Time.realtimeSinceStartup < endTime);
    }

    private static void RestoreSemiPersistent<TValue, TContainer>(TContainer[] list, SceneData.PersistentItemDataCollection<TValue, TContainer> collection)
        where TContainer : SceneData.SerializableItemData<TValue>, new()
    {
        if (list != null)
        {
            foreach (TContainer container in list)
            {
                if (!collection.scenes.ContainsKey(container.SceneName))
                {
                    collection.scenes.Add(container.SceneName, []);
                }

                collection.scenes[container.SceneName][container.ID] = new PersistentItemData<TValue>
                {
                    SceneName = container.SceneName,
                    ID = container.ID,
                    Value = container.Value,
                    Mutator = container.Mutator,
                    IsSemiPersistent = true,
                };
            }
        }
    }

    //these are toggleable, as they will prevent glitches from persisting
    private void SaveStateGlitchFixes()
    {
        var rb2d = HeroController.instance.GetComponent<Rigidbody2D>();

        //float
        HeroController.instance.AffectedByGravity(true);
        rb2d.gravityScale = 0.79f;

        //invuln
        HeroController.instance.gameObject.LocateMyFSM("Roar and Wound States").FsmVariables.FindFsmBool("Force Roar Lock").Value = false;
        HeroController.instance.cState.invulnerable = false;

        //no clip
        rb2d.bodyType = RigidbodyType2D.Dynamic;

        //bench storage
        GameManager.instance.SetPlayerDataBool(nameof(PlayerData.atBench), false);

        if (HeroController.SilentInstance != null)
        {
            if (HeroController.instance.cState.onConveyor || HeroController.instance.cState.onConveyorV || HeroController.instance.cState.inConveyorZone)
            {
                HeroController.instance.GetComponent<ConveyorMovementHero>()?.StopConveyorMove();
                HeroController.instance.cState.inConveyorZone = false;
                HeroController.instance.cState.onConveyor = false;
                HeroController.instance.cState.onConveyorV = false;
            }

            HeroController.instance.cState.nearBench = false;
        }

        // Pogo storage
        if (HeroController.instance.currentDownspike)
        {
            HeroController.instance.currentDownspike.CancelAttack();
        }
    }

    //Moving all HUD related code to here for clarity
    private void HUDFixes()
    {
        Object.FindAnyObjectByType<InventoryPaneList>()?.gameObject?.LocateMyFSM("Inventory Control")?.SetState("Close");

        if (CurrencyCounter._currencyCounters.TryGetValue(CurrencyType.Money, out List<CurrencyCounter> list))
        {
            foreach (CurrencyCounter counter in list)
            {
                counter.geoTextMesh.Text = data.savedPd.geo.ToString();
            }
        }
        if (CurrencyCounter._currencyCounters.TryGetValue(CurrencyType.Shard, out list))
        {
            foreach (CurrencyCounter counter in list)
            {
                counter.geoTextMesh.Text = data.savedPd.ShellShards.ToString();
            }
        }

        PlayerData.instance.health = data.savedPd.health;

        // Resets maggots, lifeblood overdose, buff tools, etc.
        HeroController.instance.ClearEffects();

        // Need to be done after ClearEffects()
        if (data.isMaggoted)
        {
            HeroController.instance.cState.isMaggoted = true; // Avoids sound effect
            HeroController.instance.SetIsMaggoted(true);
            Utils.FindFSM("Maggots", "Maggot Effect").SetState("Is Maggoted?");
        }

        if (data.fleaBrewTimer > 0f)
        {
            HeroController.instance.ActivateQuickening();
            HeroController.instance.quickeningTimeLeft = data.fleaBrewTimer;
        }

        HeroController.instance.hunterUpgState = new HeroController.HunterUpgCrestStateInfo { CurrentMeterHits = data.evoState };

        // Reset timers
        if (ToolItemManager.IsToolEquipped("Sprintmaster"))
        {
            HeroController.instance.gameObject.LocateMyFSM("Sprint Silk Usage").SetState("Reset Timer");
        }
        HeroController.instance.SetFrostAmount(0f);

        // TODO: restore blue health instead of clearing it
        PlayerData.instance.healthBlue = 0;
        EventRegister.SendEvent("HEALTH UPDATE");

        HudHelper.RefreshMasks();
        HudHelper.RefreshSpool();

        // Spawns tool icons if they weren't already visible
        EventRegister.SendEvent("LAST HP ADDED");

        // Update active crest behind health display
        BindOrbHudFrame bindOrb = Object.FindAnyObjectByType<BindOrbHudFrame>();
        if (bindOrb)
        {
            bindOrb.isActive = true;
            bindOrb.currentFrameCrest = null;
            bindOrb.Refresh(true, false);
        }
    }
    #endregion

    #region helper functionality
    public bool IsSet() => !string.IsNullOrEmpty(data.saveStateIdentifier);

    public override string ToString() => IsSet() ? data.saveStateIdentifier : Localization.Get("SAVESTATEPANEL_EMPTY");
    #endregion
}