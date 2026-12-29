using BepInEx;
using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.Patches;
using DebugMod.SaveStates;
using DebugMod.UI;
using DebugMod.UI.CommandPalette;
using HarmonyLib;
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

    public static Settings settings { get; set; } = new();
    private static bool settingsLoaded;
    private static bool settingsBatchActive;
    internal static bool modsFinishedLoading;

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
    internal static string saveLevelStateAction;

    public static bool Invincible => playerInvincible || noclip && settings.NoclipGivesInvincibility;

    /// <summary>
    /// Custom crests added by other mods (crest name to tile icon), shown after the base game crests. See AddCustomCrest.
    /// </summary>
    internal readonly Dictionary<string, Sprite> CustomCrests = new();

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
                if (attr.requiresGameVersion > VersionHelper.Minor) continue;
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
        harmony.PatchAll(typeof(BasePatches));

        SceneManager.activeSceneChanged += LevelActivated;

        if (modsFinishedLoading)
        {
            // Probably unreachable
            OnFinishedLoadingMods();
        }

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

    internal static void OnFinishedLoadingMods()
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

    internal static void SaveSettingsBatch(Action changes)
    {
        settingsBatchActive = true;
        changes();
        settingsBatchActive = false;
        SaveSettings();
    }

    internal static void SaveSettings()
    {
        if (!settingsLoaded || settingsBatchActive)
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

    internal static void LoadCharacter()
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
            LogConsole($"DebugMod {Version} on Silksong {VersionHelper.GameVersion}");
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

    internal static void OnLevelUnload()
    {
        _unloadTime = Time.realtimeSinceStartup;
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

    /// <summary>
    /// Adds a custom crest to the Crests section of the main panel, with a tile that unlocks and locks it like base game crests. 
    /// Custom crests appear after the base game crests, before the Vesticrest, in the order they're added.
    /// </summary>
    /// <param name="crestName">The crest's name, as used by ToolItemManager.GetCrestByName</param>
    /// <param name="icon">The image shown on the tile</param>
    [PublicAPI]
    public static void AddCustomCrest(string crestName, Sprite icon)
    {
        if (!instance.CustomCrests.TryAdd(crestName, icon))
        {
            instance.CustomCrests[crestName] = icon; // Crest already exists; overwrite with warning
            DebugMod.LogWarn($"Overwrote custom crest {crestName}; check AddCustomCrest is only called once.");
        }

        if (MainPanel.Instance != null)
        {
            LogDebug($"Custom crest {crestName} was added after the menus were built, rebuilding them. Add it earlier (e.g. in Awake) to avoid this");
            GUIController.Instance.BuildMenus();
        }
    }

    /// <summary>
    /// Adds a custom crest to the Crests section of the main panel, with a tile that unlocks and locks it like base game crests. 
    /// Custom crests appear after the base game crests, before the Vesticrest, in the order they're added.
    /// </summary>
    /// <param name="crestName">The crest's name, as used by ToolItemManager.GetCrestByName</param>
    /// <param name="icon">The image shown on the tile; this is automatically converted to a Sprite.</param>
    [PublicAPI]
    public static void AddCustomCrest(string crestName, Texture2D tex)
    {
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero);
        AddCustomCrest(crestName, sprite);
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
