using DebugMod.Keybinds;
using System.Collections.Generic;

namespace DebugMod;

public class Settings
{
    public Dictionary<string, Binding> binds = new();

    private string lastLoadedPack = "";
    private string mainPanelCurrentTab;
    private int showHitBoxes;
    private bool showCursorWhileUnpaused;
    private bool loadSavestateOnDeath;

    private bool mainPanelVisible = true;
    private bool enemiesPanelVisible = true;
    private bool consoleVisible = true;
    private bool infoPanelVisible = true;
    private bool saveStatePanelVisible = true;
    private bool saveStatePanelExpanded = false;

    private bool logUnityExceptions = true;
    private bool noclipGivesInvincibility = true;

    // TODO(port): turn these into mod menu config entries
    private float noclipSpeedModifier = 1f;
    private bool altInfoPanel;
    private bool expandedInfoPanel;
    private float fastForwardMultiplier = 4f;

    private bool disableBossHpBars;
    
    private bool safeSavestateLoading;
    private bool savestateNumpadKeys;

    public string LastLoadedPack
    {
        get => lastLoadedPack;
        set
        {
            lastLoadedPack = value;
            DebugMod.SaveSettings();
        }
    }

    public string MainPanelCurrentTab
    {
        get => mainPanelCurrentTab;
        set
        {
            mainPanelCurrentTab = value;
            DebugMod.SaveSettings();
        }
    }

    public int ShowHitBoxes
    {
        get => showHitBoxes;
        set
        {
            showHitBoxes = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ShowCursorWhileUnpaused
    {
        get => showCursorWhileUnpaused;
        set
        {
            showCursorWhileUnpaused = value;
            DebugMod.SaveSettings();
        }
    }

    public bool LoadSavestateOnDeath
    {
        get => loadSavestateOnDeath;
        set
        {
            loadSavestateOnDeath = value;
            DebugMod.SaveSettings();
        }
    }

    public bool MainPanelVisible
    {
        get => mainPanelVisible;
        set
        {
            mainPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool EnemiesPanelVisible
    {
        get => enemiesPanelVisible;
        set
        {
            enemiesPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ConsoleVisible
    {
        get => consoleVisible;
        set
        {
            consoleVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool InfoPanelVisible
    {
        get => infoPanelVisible;
        set
        {
            infoPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SaveStatePanelVisible
    {
        get => saveStatePanelVisible;
        set
        {
            saveStatePanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SaveStatePanelExpanded
    {
        get => saveStatePanelExpanded;
        set
        {
            saveStatePanelExpanded = value;
            DebugMod.SaveSettings();
        }
    }

    public bool LogUnityExceptions
    {
        get => logUnityExceptions;
        set
        {
            logUnityExceptions = value;
            DebugMod.SaveSettings();
        }
    }

    public bool NoclipGivesInvincibility
    {
        get => noclipGivesInvincibility;
        set
        {
            noclipGivesInvincibility = value;
            DebugMod.SaveSettings();
        }
    }

    public float NoClipSpeedModifier
    {
        get => noclipSpeedModifier;
        set
        {
            noclipSpeedModifier = value;
            DebugMod.SaveSettings();
        }
    }

    public bool AltInfoPanel
    {
        get => altInfoPanel;
        set
        {
            altInfoPanel = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ExpandedInfoPanel
    {
        get => expandedInfoPanel;
        set
        {
            expandedInfoPanel = value;
            DebugMod.SaveSettings();
        }
    }

    public float FastForwardMultiplier
    {
        get => fastForwardMultiplier;
        set
        {
            fastForwardMultiplier = value;
            DebugMod.SaveSettings();
        }
    }

    public bool DisableBossHpBars
    {
        get => disableBossHpBars;
        set
        {
            disableBossHpBars = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SafeSaveStateLoading
    {
        get => safeSavestateLoading;
        set
        {
            safeSavestateLoading = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SavestateNumpadKeys
    {
        get => savestateNumpadKeys;
        set
        {
            savestateNumpadKeys = value;
            DebugMod.SaveSettings();
        }
    }
}