using BepInEx;
using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.SaveStates;
using DebugMod.UI;
using DebugMod.UI.CommandPalette;
using GlobalEnums;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using JetBrains.Annotations;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DebugMod;

[BepInAutoPlugin("io.github.hk-speedrunning.debugmod")]
[BepInDependency("org.silksong-modding.modlist", "0.2.0")]
[HarmonyPatch]
public partial class DebugMod : BaseUnityPlugin
{
    private static GameManager _gm;
    private static InputHandler _ih;
    private static HeroController _hc;
    private static GameObject _refKnight;
    private static CameraController _refCamera;
    private static Collider2D _refHeroCollider;
    private static LightBlurredBackground _lbb;

    internal static GameManager GM => _gm != null ? _gm : (_gm = GameManager.SilentInstance);
    internal static InputHandler IH => _ih != null ? _ih : (_ih = GM.inputHandler);
    internal static HeroController HC => _hc != null ? _hc : (_hc = HeroController.instance);
    internal static GameObject RefKnight => _refKnight != null ? _refKnight : (_refKnight = HC.gameObject);
    internal static CameraController RefCamera => _refCamera != null ? _refCamera : (_refCamera = GM.cameraCtrl);
    internal static Collider2D RefHeroCollider => _refHeroCollider != null ? _refHeroCollider : (_refHeroCollider = RefKnight.GetComponent<Collider2D>());
    internal static LightBlurredBackground LBB => _lbb != null ? _lbb : (_lbb = GameObject.FindFirstObjectByType<LightBlurredBackground>());

    //used to stop hazard coros
    internal static IEnumerator CurrentInvulnCoro;
    internal static IEnumerator CurrentDieCoro;
    internal static IEnumerator CurrentPlayerDeadCoro;


    public static DebugMod instance;
    private Harmony harmony;

    public static readonly string GameVersion = Constants.GetConstantValue<string>("GAME_VERSION");

    public static Settings settings { get; set; } = new Settings();
    private static bool settingsLoaded;

    public static readonly CommandPaletteRegistry CommandPaletteRegistry = new();

    public static readonly string ModBaseDirectory = Path.Combine(Application.persistentDataPath, "DebugModData");

    private static float _loadTime;
    private static float _unloadTime;
    private static bool _loadingChar;

    internal static HitInstance? lastHit;
    internal static int lastDamage;
    [CanBeNull] internal static HealthManager.DamageScalingConfig lastScaling;
    internal static int lastScaleLevel;

    public static bool infiniteHP;
    public static bool infiniteSilk;
    public static bool infiniteTools;
    public static bool playerInvincible;
    public static bool noclip;
    internal static Vector3 noclipPos;
    public static bool heroColliderDisabled;
    public static bool cameraFollow;
    public static bool KeyBindLock;
    public static bool overrideLoadLockout = false;
    public static int extraNailDamage;
    public static bool forcePaused;
    public static bool freeEquip;

    public static bool Invincible => playerInvincible || noclip && settings.NoclipGivesInvincibility;

    public static readonly Dictionary<string, BindAction> bindActions = new();
    internal static readonly Dictionary<MethodInfo, BindAction> bindsByMethod = new();
    public static event Action<string, Binding?> bindUpdated;

    public void Awake()
    {
        settings.InitMenu(Config);
        LoadSettings();

        if (settings.LogUnityExceptions
            // If there's an existing unity log source, then messages are logged already
            // so no need to log them separately
            && !BepInEx.Logging.Logger.Sources.Any(x => x is BepInEx.Logging.UnityLogSource))
        {
            Application.logMessageReceived += HandleUnityLog;
        }

        bindActions.Clear();
        foreach (MethodInfo method in typeof(BindableFunctions).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            object[] attributes = method.GetCustomAttributes(typeof(BindableMethod), false);

            if (attributes.Any())
            {
                BindableMethod attr = (BindableMethod)attributes[0];
                BindAction action = new(attr, method);
                bindActions.Add(action.Name, action);
                bindsByMethod.Add(method, action);
            }
        }

        if (!settings.binds.ContainsKey("MODUI_TOGGLEALLUI"))
        {
            LogWarn("Toggle All UI was unset, resetting to the default value");
            settings.binds.Add("MODUI_TOGGLEALLUI", KeyCode.F2);
            SaveSettings();
        }

        if (!settings.binds.ContainsKey("MODUI_TOGGLECOMMANDPALETTE"))
        {
            settings.binds.Add("MODUI_TOGGLECOMMANDPALETTE", new Binding(Modifier.Ctrl, KeyCode.P));
        }

        if (!settings.binds.ContainsKey("CHEATS_NOCLIPSPEEDINCREASE"))
        {
            settings.binds.Add("CHEATS_NOCLIPSPEEDINCREASE", new Binding(KeyCode.LeftShift));
        }

        // Updates the config entries
        bindUpdated?.Invoke("MODUI_TOGGLEALLUI", settings.binds["MODUI_TOGGLEALLUI"]);
        bindUpdated?.Invoke("MODUI_TOGGLECOMMANDPALETTE", settings.binds["MODUI_TOGGLECOMMANDPALETTE"]);

        SaveStateManager.Initialize();
        TimeScale.Initialize();

        harmony = new Harmony(Id);
        harmony.PatchAll();

        SceneManager.activeSceneChanged += LevelActivated;
        ModHooks.AfterSavegameLoadHook += LoadCharacter;
        ModHooks.NewGameHook += NewCharacter;
        ModHooks.BeforeSceneLoadHook += OnLevelUnload;
        ModHooks.TakeHealthHook += PlayerDamaged;
        ModHooks.BeforePlayerDeadHook += PlayerDied;
        ModHooks.FinishedLoadingModsHook += OnFinishedLoadingMods;

        KeyBindLock = false;

        bool isHotReload = GameManager.SilentInstance != null;
        if (isHotReload)
        {
            OnFinishedLoadingMods();
        }

        Log("Initialized");
    }

    private void HandleUnityLog(string condition, string stackTrace, LogType type)
    {
        if (type is LogType.Error or LogType.Exception && condition.Contains("Exception"))
        {
            string message = $"[UNITY] {condition}\n{stackTrace}";
            LogError(message.Trim());
        }
    }

    private void OnFinishedLoadingMods()
    {
        UICommon.LoadResources();
        GUIController.Instance.BuildMenus();
        SceneWatcher.Init();

        CommandPaletteCommands.Initialize();
    }

    private void OnEnable() => TimeScale.Initialize();
    private void OnDisable() => TimeScale.Reset();
    private void OnDestroy()
    {
        harmony?.UnpatchSelf();

        Application.logMessageReceived -= HandleUnityLog;

        SceneManager.activeSceneChanged -= LevelActivated;
        ModHooks.AfterSavegameLoadHook -= LoadCharacter;
        ModHooks.NewGameHook -= NewCharacter;
        ModHooks.BeforeSceneLoadHook -= OnLevelUnload;
        ModHooks.TakeHealthHook -= PlayerDamaged;
        ModHooks.BeforePlayerDeadHook -= PlayerDied;
        ModHooks.FinishedLoadingModsHook -= OnFinishedLoadingMods;

        SceneWatcher.Unload();
        CocoonPreviewer.Unload();
        GUIController.Unload();

        TimeScale.Release();
    }

    public DebugMod()
    {
        instance = this;
    }

    private static void LoadSettings()
    {
        try
        {
            Directory.CreateDirectory(ModBaseDirectory);

            string path = Path.Combine(ModBaseDirectory, "Settings.json");

            if (File.Exists(path))
            {
                settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(path));
                settings ??= new Settings();
                Log("Loaded settings");
            }
        }
        catch (Exception e)
        {
            LogError($"Error loading settings: {e}");
        }
        finally
        {
            // Very important to always set this, as settings can't be saved if false
            settingsLoaded = true;
        }
    }

    internal static void SaveSettings()
    {
        if (!settingsLoaded)
        {
            return;
        }

        settings.binds = new Dictionary<string, Binding>(settings.binds.OrderBy(pair => pair.Key));

        try
        {
            string path = Path.Combine(ModBaseDirectory, "Settings.json");
            File.WriteAllText(path, JsonConvert.SerializeObject(settings, Formatting.Indented));
        }
        catch (Exception e)
        {
            LogError($"Error saving settings: {e}");
        }
    }

    public static void UpdateBind(string name, Binding? binding)
    {
        if (binding.HasValue)
        {
            settings.binds[name] = binding.Value;
        }
        else
        {
            settings.binds.Remove(name);
            KeybindManager.CancelRebind(name);
        }
        SaveSettings();
        bindUpdated?.Invoke(name, binding);
    }

    private int PlayerDamaged(int damageAmount)
    {
        int damage = infiniteHP ? 0 : damageAmount;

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

        if (settings.LoadSavestateOnDeath && WillDie() && SaveState.loadingSavestate == null && SaveStateManager.GetQuickState().IsSet())
        {
            LogConsole("Lethal damage prevented, savestate loading");
            StartCoroutine(Routine());
            return 0;

            IEnumerator Routine()
            {
                yield return new WaitForSecondsRealtime(0.3f);
                SaveStateManager.LoadState(SaveStateManager.GetQuickState());
            }
        }

        return damage;
    }

    //save coros so they can be forcibly stopped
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

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Invulnerable))]
    [HarmonyPostfix]
    private static void OnInvulnerable(HeroController __instance, IEnumerator __result)
    {
        CurrentInvulnCoro = __result;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDead))]
    [HarmonyPostfix]
    private static void OnPlayerDead(IEnumerator __result)
    {
        CurrentPlayerDeadCoro = __result;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Die))]
    [HarmonyPostfix]
    private static void OnDie(IEnumerator __result)
    {
        CurrentDieCoro = __result;
    }

    private void NewCharacter() => LoadCharacter(null);

    private void LoadCharacter(SaveGameData saveGameData)
    {
        ConsolePanel.Instance?.Reset();

        playerInvincible = false;
        infiniteHP = false;
        infiniteSilk = false;
        noclip = false;
        extraNailDamage = 0;

        lastHit = null;
        lastDamage = 0;
        lastScaling = null;
        lastScaleLevel = 0;

        _loadingChar = true;
    }

    private void LevelActivated(Scene sceneFrom, Scene sceneTo)
    {
        string sceneName = sceneTo.name;

        if (_loadingChar)
        {
            string playtime = TimeSpan.FromSeconds(PlayerData.instance.playTime).ToString(@"hh\:mm\:ss");
            LogConsole($"DebugMod {Version} on Silksong {GameVersion}");
            LogConsole($"\tSave slot: {PlayerData.instance.profileID}");
            LogConsole($"\tProfile playtime: {playtime}");
            LogConsole($"\tCompletion: {PlayerData.instance.completionPercentage}%");

            GUIController.Instance.respawnSceneWatch = PlayerData.instance.respawnScene;
            _loadingChar = false;
        }

        if (GM && GM.IsGameplayScene())
        {
            _loadTime = Time.realtimeSinceStartup;
            LogConsole("New scene loaded: " + sceneName);
            VisualMaskHelper.OnSceneChange(sceneTo);
        }
    }

    private string OnLevelUnload(string toScene)
    {
        _unloadTime = Time.realtimeSinceStartup;

        return toScene;
    }

    private void PlayerDied()
    {
        LogConsole("Hero death detected");
        LogConsole($"\tGame playtime: {PlayerData.instance.playTime}");
        LogConsole($"\tRespawn scene: {PlayerData.instance.respawnScene}");
        LogConsole($"\tCocoon scene: {PlayerData.instance.HeroCorpseScene}");
        LogConsole($"\tCocoon rosaries: {PlayerData.instance.HeroCorpseMoneyPool}");
    }

    public static string GetSceneName()
    {
        if (GM == null)
        {
            LogWarn("GameManager reference is null in GetSceneName");
            return "";
        }

        string sceneName = GM.GetSceneNameString();
        return sceneName;
    }

    public static float GetLoadTime()
    {
        return (float)Math.Round(_loadTime - _unloadTime, 2);
    }

    [HarmonyPatch(typeof(PlayerData), nameof(PlayerData.nailDamage), MethodType.Getter)]
    [HarmonyPostfix]
    private static int Get_NailDamage(int nailDamage)
    {
        return nailDamage + extraNailDamage;
    }


    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.TakeDamage))]
    [HarmonyPrefix]
    private static void TakeDamage(HealthManager __instance, HitInstance hitInstance)
    {
        HitInstance scaled = __instance.ApplyDamageScaling(hitInstance);
        lastHit = scaled;
        lastDamage = __instance.damageOverride ? 1 : Mathf.RoundToInt(scaled.DamageDealt * scaled.Multiplier);

        lastScaling = __instance.damageScaling;

        int scaleLevel = hitInstance.DamageScalingLevel - 1;
        if (hitInstance.IsUsingNeedleDamageMult)
        {
            scaleLevel = PlayerData.instance.nailUpgrades;
        }
        else if (hitInstance.RepresentingTool && hitInstance.RepresentingTool.Type != ToolItemType.Skill)
        {
            scaleLevel = PlayerData.instance.ToolKitUpgrades;
        }
        lastScaleLevel = scaleLevel;
    }

    // Prevents clipping through water when invincible
    [HarmonyPatch(typeof(SurfaceWaterRegion), nameof(SurfaceWaterRegion.OnTriggerEnter2D))]
    [HarmonyPrefix]
    private static void OnTriggerEnter2D_Prefix(Collider2D collision)
    {
        if (collision.gameObject.GetComponent<HeroController>() && Invincible)
        {
            PlayerData.instance.isInvincible = false;
        }
    }

    [HarmonyPatch(typeof(SurfaceWaterRegion), nameof(SurfaceWaterRegion.OnTriggerEnter2D))]
    [HarmonyPostfix]
    private static void OnTriggerEnter2D_Postfix()
    {
        if (Invincible)
        {
            PlayerData.instance.isInvincible = true;
        }
    }

    // Prevents savestates loaded while in water from warping to the wrong point.
    [HarmonyPatch(typeof(HeroWaterController), nameof(HeroWaterController.TumbleOut))]
    [HarmonyPrefix]
    private static bool HeroWaterController_TumbleOut_Prefix(HeroWaterController __instance)
    {
        if (SaveState.loadingSavestate == null) return true;

        __instance.ExitedWater();
        return false;
    }

    // Bounce off lava when invincible so the player doesn't just fall through the map
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
    [HarmonyPrefix]
    private static bool HeroController_TakeDamage(GameObject go, HazardType hazardType)
    {
        if (Invincible)
        {
            PlayerData.instance.isInvincible = true;
        }

        if (Invincible && !noclip && hazardType == HazardType.LAVA && go.name.Contains("Lava Box"))
        {
            HeroController.instance.ShroomBounce();
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeSilk), typeof(int), typeof(SilkSpool.SilkTakeSource))]
    [HarmonyPrefix]
    private static void TakeSilk(ref int amount)
    {
        if (infiniteSilk)
        {
            amount = 0;
        }
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.DoSpecialDamage))]
    [HarmonyPrefix]
    private static bool HeroController_DoSpecialDamage()
    {
        return !Invincible;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.CanBeBarnacleGrabbed))]
    [HarmonyPrefix]
    private static bool HeroController_CanBeBarnacleGrabbed(ref bool __result)
    {
        // This function does not check for invincibility, unlike other types of grabs
        if (Invincible)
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

    [HarmonyPatch(typeof(InventoryItemToolManager), nameof(InventoryItemToolManager.CanChangeEquips), [])]
    [HarmonyPrefix]
    private static bool InventoryItemToolManager_CanChangeEquips(ref bool __result)
    {
        if (freeEquip)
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
        if (freeEquip && !value)
        {
            // Would normally be called by the inventory FSM,
            // but the action is skipped if atBench is false
            ToolItemManager.SendEquippedChangedEvent();
        }
    }

    /// <summary>
    /// Add all public static methods on a type to the keybinds list. Methods must be decorated with the BindableMethod attribute.
    /// </summary>
    [PublicAPI]
    public static void AddToKeyBindList(Type BindableFunctionsClass)
    {
        foreach (MethodInfo method in BindableFunctionsClass.GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (method.GetCustomAttribute<BindableMethod>(false) is BindableMethod attr)
            {
                Log($"Adding new keybind: {attr.name} (from {BindableFunctionsClass.Name})");
                BindAction action = new(attr, method);
                bindActions.Add(action.Name, action);
                bindsByMethod.Add(method, action);
            }
        }
    }

    /// <summary>
    /// Add an action to the keybinds list.
    /// </summary>
    [PublicAPI]
    public static void AddActionToKeyBindList(Action method, string name, string category)
    {
        AddActionToKeyBindList(method, name, category, true);
    }

    /// <summary>
    /// Add an action to the keybinds list.
    /// </summary>
    [PublicAPI]
    public static void AddActionToKeyBindList(Action method, string name, string category, bool allowLock)
    {
        Log($"Adding new keybind: {name}");
        BindAction action = new(name, category, allowLock, method);
        bindActions.Add(action.Name, action);
        bindsByMethod.Add(method.Method, action);
    }

    /// <summary>
    /// Add an action to the keybinds list.
    /// </summary>
    [PublicAPI]
    public static void AddActionToKeyBindList(Action<KeybindEvent> method, string name, string category, bool allowLock)
    {
        Log($"Adding new keybind: {name}");
        BindAction action = new(name, category, allowLock, method);
        bindActions.Add(action.Name, action);
        bindsByMethod.Add(method.Method, action);
    }

    [PublicAPI]
    public enum InfoPanelColumn
    {
        LEFT,
        RIGHT
    }

    /// <summary>
    /// Add custom text to be displayed in the info panel.
    /// </summary>
    [PublicAPI]
    public static void AddTextToInfoPanel(string label, Func<string> dataGenerator, InfoPanelColumn column = InfoPanelColumn.LEFT)
    {
        var list = column == InfoPanelColumn.LEFT ? InfoPanel.LeftColumnInjects : InfoPanel.RightColumnInjects;
        list.Add(new(label, dataGenerator));
    }

    /// <summary>
    /// Add a new language sheet to be used when localizing text in the UI. Useful for adding to existing menus.
    /// </summary>
    /// <param name="sheet">The name of the sheet, such as Mods.YourModId</param>
    [PublicAPI]
    public static void AddTranslationSheet(string sheet)
    {
        Localization.AddSheet(sheet);
    }

    public static void LogDebug(string message)
    {
        instance.Logger.LogDebug(message);
    }

    public static void Log(string message)
    {
        instance.Logger.LogInfo(message);
    }

    public static void LogWarn(string message)
    {
        instance.Logger.LogWarning(message);
    }

    public static void LogError(string message)
    {
        instance.Logger.LogError(message);
    }

    public static void LogConsole(string message)
    {
        ConsolePanel.Log(message);
    }
}