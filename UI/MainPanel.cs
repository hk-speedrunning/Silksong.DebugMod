using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.SaveStates;
using DebugMod.UI.Canvas;
using DebugMod.UI.CommandPalette;
using DebugMod.UI.Dialogs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
// ReSharper disable AccessToModifiedClosure

namespace DebugMod.UI;

public class MainPanel : CanvasPanel
{
    public static int TabButtonHeight => UICommon.ScaleHeight(20);
    public static int ScrollbarWidth => UICommon.ScaleWidth(11);
    public static int SectionEndPadding => UICommon.ScaleHeight(20);
    public static int SectionHeaderFontSize => UICommon.ScaleHeight(30);
    public static int SectionHeaderHeight => UICommon.ScaleHeight(30);
    public static int KeybindHeaderFontSize => UICommon.ScaleHeight(20);
    public static int ListingHeight => UICommon.ScaleHeight(16);
    public static int SubheaderFontSize => UICommon.ScaleHeight(18);

    public static MainPanel Instance { get; private set; }

    private static readonly List<string> keybindCategoryOrder =
    [
        "CATEGORY_CHEATS",
        "CATEGORY_SAVESTATES",
        "CATEGORY_MODUI",
        "CATEGORY_TIME",
        "CATEGORY_ENEMIES",
        "CATEGORY_SKILLS",
        "CATEGORY_UPGRADES",
        "CATEGORY_TOOLS",
        "CATEGORY_CONSUMABLES",
        "CATEGORY_MASKSANDSPOOLS",
        "CATEGORY_VISUAL",
        "CATEGORY_MISC"
    ];

    private readonly List<CanvasPanel> tabs = [];
    private readonly List<CanvasButton> tabButtons = [];

    // Convenience fields for building
    private PanelBuilder currentTab;
    private CanvasPanel currentRow;
    private int rowCounter;
    private int[] rowPositions;
    private int[] rowWidths;
    private int rowIndex;
    private int lastRowCount;

    public static void BuildPanel()
    {
        Instance = new MainPanel();
        Instance.Build();
    }

    public MainPanel() : base(nameof(MainPanel))
    {
        LocalPosition = new Vector2(Screen.width - UICommon.ScreenMargin - UICommon.RightSideWidth,
            UICommon.ScreenMargin);
        Size = new Vector2(UICommon.RightSideWidth, UICommon.MainPanelHeight);
        OnUpdate += DoUpdate;

        AddTab("MAINPANEL_TAB_GAMEPLAY");

        AppendSectionHeader("CATEGORY_CHEATS");
        AppendRow(1, 1, 1);
        AppendToggleControl("CHEATS_NOCLIP", () => DebugMod.noclip, BindableFunctions.ToggleNoclip);
        AppendToggleControl("CHEATS_INVINCIBILITY", () => DebugMod.playerInvincible,
            BindableFunctions.ToggleInvincibility);
        AppendToggleControl("CHEATS_INFINITEJUMP", () => PlayerData.instance.infiniteAirJump,
            BindableFunctions.ToggleInfiniteJump);
        AppendRow(1, 1, 1);
        AppendToggleControl("CHEATS_INFINITEHP", () => DebugMod.infiniteHP, BindableFunctions.ToggleInfiniteHP);
        AppendToggleControl("CHEATS_INFINITESILK", () => DebugMod.infiniteSilk, BindableFunctions.ToggleInfiniteSilk);
        AppendRow(2, 1);
        AppendToggleControl("CHEATS_TOGGLEHEROCOLLIDER", () => DebugMod.heroColliderDisabled,
            BindableFunctions.ToggleHeroCollider);
        AppendBasicControl("CHEATS_KILLALL", BindableFunctions.KillAll);

        AppendSectionHeader("CATEGORY_MODUI");
        AppendRow(1, 1);
        AppendToggleControl("MODUI_TOGGLEALLUI", () => true, BindableFunctions.ToggleAllPanels);
        AppendToggleControl("MODUI_TOGGLECOMMANDPALETTE", () => CommandPaletteController.IsOpen,
            BindableFunctions.ToggleCommandPalette);
        AppendRow(1, 1);
        AppendToggleControl("MODUI_TOGGLEMAINPANEL", () => DebugMod.settings.MainPanelVisible,
            BindableFunctions.ToggleMainPanel);
        AppendToggleControl("MODUI_TOGGLEENEMIESPANEL", () => DebugMod.settings.EnemiesPanelVisible,
            BindableFunctions.ToggleEnemiesPanel);
        AppendRow(1, 1);
        AppendToggleControl("MODUI_TOGGLECONSOLEPANEL", () => DebugMod.settings.ConsoleVisible,
            BindableFunctions.ToggleConsolePanel);
        AppendToggleControl("MODUI_TOGGLESAVESTATESPANEL", () => DebugMod.settings.SaveStatePanelVisible,
            BindableFunctions.ToggleSaveStatePanel);
        AppendRow(1, 1);
        AppendToggleControl("MODUI_TOGGLEINFOPANEL", () => DebugMod.settings.InfoPanelVisible,
            BindableFunctions.ToggleInfoPanel);
        AppendToggleControl("MODUI_ALWAYSSHOWCURSOR", () => DebugMod.settings.ShowCursorWhileUnpaused,
            BindableFunctions.ToggleAlwaysShowCursor);

        AppendSectionHeader("CATEGORY_TIME");
        AppendRow(1);
        AppendNumericControl(
            "TIME_TIMESCALE",
            () => TimeScale.CustomTimeScale,
            1f,
            f =>
            {
                if (f >= 0f)
                {
                    TimeScale.CustomTimeScale = f;
                }
            },
            BindableFunctions.TimescaleUp,
            BindableFunctions.TimescaleDown,
            BindableFunctions.TimescaleReset
        );
        AppendRow(1, 1, 1);
        AppendToggleControl("TIME_FREEZEGAME", () => TimeScale.Frozen, BindableFunctions.PauseGameNoUI);
        AppendToggleControl("TIME_FORCEPAUSE", () =>
            DebugMod.forcePaused && GameManager.instance.isPaused, BindableFunctions.ForcePause);
        AppendHoldControl("TIME_FASTFORWARD", () => !Mathf.Approximately(TimeScale.FastForwardScale, 1f),
            BindableFunctions.FastForward);
        AppendRow(1, 1);
        AppendBasicControl("TIME_ADVANCEFRAME", BindableFunctions.AdvanceFrame);
        AppendBasicControl("TIME_RESETFRAMECOUNTER", BindableFunctions.ResetFrameCounter);

        AppendSectionHeader("CATEGORY_VISUAL");
        AppendRow(1, 1);
        AppendToggleControl("VISUAL_TOGGLEHITBOXES", () => DebugMod.settings.ShowHitBoxes != 0,
            BindableFunctions.ShowHitboxes);
        AppendToggleControl("VISUAL_FORCECAMERAFOLLOW", () => DebugMod.cameraFollow,
            BindableFunctions.ForceCameraFollow);
        AppendRow(1, 1);
        AppendToggleControl("VISUAL_PREVIEWCOCOONPOSITION", CocoonPreviewToggled,
            BindableFunctions.PreviewCocoonPosition);

        static bool CocoonPreviewToggled()
        {
            CocoonPreviewer previewer = GameManager.instance.GetComponent<CocoonPreviewer>();
            if (!previewer) return false;
            return previewer.previewEnabled;
        }

        AppendToggleControl("VISUAL_TOGGLEHEROLIGHT", HeroLightToggled, BindableFunctions.ToggleHeroLight);

        static bool HeroLightToggled()
        {
            // Null propagation doesn't work on Unity objects
            GameObject hero = DebugMod.RefKnight;
            if (!hero) return false;
            Transform heroLight = hero.transform.Find("HeroLight");
            if (!heroLight) return false;
            SpriteRenderer renderer = heroLight.GetComponent<SpriteRenderer>();
            if (!renderer) return false;
            return Math.Abs(renderer.color.a) == 0;
        }

        AppendRow(1, 1, 1);
        AppendToggleControl("VISUAL_TOGGLEHUD", HUDToggled, BindableFunctions.ToggleHUD);

        static bool HUDToggled()
        {
            GameObject hud = GameCameras.instance.hudCanvas;
            if (!hud) return false;
            return !hud.activeInHierarchy;
        }

        AppendToggleControl("VISUAL_TOGGLEVIGNETTE", () => VisualMaskHelper.vignetteDisabled,
            BindableFunctions.ToggleVignette);
        AppendToggleControl("VISUAL_HIDEHERO", HideHeroToggled, BindableFunctions.HideHero);

        static bool HideHeroToggled()
        {
            GameObject hero = DebugMod.RefKnight;
            if (!hero) return false;
            tk2dSprite sprite = hero.GetComponent<tk2dSprite>();
            if (!sprite) return false;
            return Math.Abs(sprite.color.a) == 0;
        }

        AppendRow(1, 1);
        AppendToggleControl("VISUAL_TOGGLECAMERASHAKE", CameraShakeToggled, BindableFunctions.ToggleCameraShake);

        static bool CameraShakeToggled()
        {
            PlayMakerFSM cameraShake = GameCameras.instance.cameraShakeFSM;
            if (!cameraShake) return false;
            return !cameraShake.enabled;
        }

        AppendToggleControl("VISUAL_DEACTIVATEVISUALMASKS", () => VisualMaskHelper.masksDisabled,
            BindableFunctions.DoDeactivateVisualMasks);
        AppendRow(1);
        AppendNumericControl(
            "VISUAL_ZOOM",
            () => GameCameras.instance.tk2dCam.zoomFactor,
            1f,
            f =>
            {
                if (f > 0f)
                {
                    GameCameras.instance.tk2dCam.zoomFactor = f;
                    ZoomHelper.UpdateCameraFOV();
                }
            },
            BindableFunctions.ZoomIn,
            BindableFunctions.ZoomOut,
            BindableFunctions.ResetZoom
        );

        AppendSectionHeader("CATEGORY_SAVESTATES");

        AppendRow(1, 1);
        CanvasPanel importPack = null;
        importPack = AppendBasicControl("SAVESTATES_IMPORTPACK", () => ImportPackDialog.Instance.Toggle(importPack));
        CanvasPanel exportPack = null;
        exportPack = AppendBasicControl("SAVESTATES_EXPORTPACK", () => ExportPackDialog.Instance.Toggle(exportPack));

        AppendRow(1, 1);
        AppendToggleControl("SAVESTATES_SAVESTATEONDEATH", () => DebugMod.settings.LoadSavestateOnDeath,
            BindableFunctions.LoadStateOnDeath);
        AppendBasicControl("SAVESTATES_OPENSAVESTATESFOLDER",
            () => OpenFolder(SaveStateManager.saveStatesBaseDirectory));

        AppendRow(1, 1);
        AppendToggleControl("SAVESTATES_OVERRIDELOADLOCKOUT", () => DebugMod.overrideLoadLockout,
            BindableFunctions.OverrideLoadLockout);
        AppendBasicControl("SAVESTATES_OPENPACKSFOLDER", () => OpenFolder(SaveStateManager.packsBaseDirectory));

        AppendSectionHeader("CATEGORY_MISC");
        AppendRow(1, 1);
        AppendBasicControl("MISC_SETHAZARDRESPAWN", BindableFunctions.SetHazardRespawn);
        AppendBasicControl("MISC_HAZARDRESPAWN", BindableFunctions.Respawn);
        AppendRow(1, 1, 1);
        AppendBasicControl("MISC_DAMAGESELF", BindableFunctions.SelfDamage);
        AppendBasicControl("MISC_KILLSELF", BindableFunctions.KillSelf);
        AppendBasicControl("MISC_BREAKCOCOON", BindableFunctions.BreakCocoon);
        AppendRow(1, 1);
        AppendBasicControl("MISC_RESETCURRENTSCENEDATA", BindableFunctions.ResetCurrentScene);
        AppendBasicControl("MISC_BLOCKSCENEDATACHANGES", BindableFunctions.BlockCurrentSceneChanges);
        AppendRow(1, 1);
        AppendToggleControl("MISC_LOCKKEYBINDS", () => DebugMod.KeyBindLock, BindableFunctions.ToggleLockKeyBinds);
        AppendBasicControl("MISC_RESETALL", BindableFunctions.Reset);

        AddTab("MAINPANEL_TAB_ITEMS");

        AppendSectionHeader("CATEGORY_SKILLS");
        AppendRow(1);
        AppendBasicControl("SKILLS_ALLSKILLS", BindableFunctions.GiveAllSkills);
        AppendTileRow(5);
        AppendLabeledTile("HK_SKILLS_MOTHWINGCLOAK", () => PlayerData.instance.hasDash, BindableFunctions.ToggleMothwingCloak, "MothwingCloak");
        AppendLabeledTile("HK_SKILLS_MANTISCLAW", () => PlayerData.instance.hasWalljump, BindableFunctions.ToggleMantisClaw, "MantisClaw");
        AppendLabeledTile("HK_SKILLS_CRYSTALHEART", () => PlayerData.instance.hasSuperDash, BindableFunctions.ToggleCrystalHeart, "CrystalHeart");
        AppendLabeledTile("HK_SKILLS_MONARCHWINGS", () => PlayerData.instance.hasDoubleJump, BindableFunctions.ToggleMonarchWings, "MonarchWings");
        AppendLabeledTile("HK_SKILLS_ISMASTEAR", () => PlayerData.instance.hasAcidArmour, BindableFunctions.ToggleIsmasTear, "IsmasTear");
        AppendTileRow(5);
        AppendLabeledTile("HK_SKILLS_SHADECLOAK", () => PlayerData.instance.hasShadowDash, BindableFunctions.ToggleShadeCloak, "ShadeCloak");
        AppendLabeledTile("HK_SKILLS_DREAMNAIL", () => PlayerData.instance.hasDreamNail, BindableFunctions.ToggleDreamNail, "DreamNail1");
        AppendLabeledTile("HK_SKILLS_DREAMGATE", () => PlayerData.instance.hasDreamGate, BindableFunctions.ToggleDreamGate, "DreamGate");
        AppendLabeledTile("HK_SKILLS_AWOKENDREAMNAIL", () => PlayerData.instance.dreamNailUpgraded, BindableFunctions.ToggleAwokenDreamNail, "DreamNail2");
        AppendLabeledTile("HK_SKILLS_CYCLONESLASH", () => PlayerData.instance.hasCyclone, BindableFunctions.ToggleCycloneSlash, "NailArt_CycloneSlash");
        AppendTileRow(5);
        AppendLabeledTile("HK_SKILLS_DASHSLASH", () => PlayerData.instance.hasUpwardSlash, BindableFunctions.ToggleDashSlash, "NailArt_DashSlash");
        AppendLabeledTile("HK_SKILLS_GREATSLASH", () => PlayerData.instance.hasDashSlash, BindableFunctions.ToggleGreatSlash, "NailArt_GreatSlash");
        AppendTileRow(3);
        AppendSpellTile("HK_SKILLS_FIREBALL", "Spell_Fireball", () => PlayerData.instance.fireballLevel,
            value => PlayerData.instance.SetInt(nameof(PlayerData.fireballLevel), value));
        AppendSpellTile("HK_SKILLS_QUAKE", "Spell_Quake", () => PlayerData.instance.quakeLevel,
            value => PlayerData.instance.SetInt(nameof(PlayerData.quakeLevel), value));
        AppendSpellTile("HK_SKILLS_SCREAM", "Spell_Scream", () => PlayerData.instance.screamLevel,
            value => PlayerData.instance.SetInt(nameof(PlayerData.screamLevel), value));

        AppendSectionHeader("CATEGORY_UPGRADES");
        AppendTileRow(2);
        CanvasPanel nailTile = AppendIncrementTile("UPGRADES_NEEDLEDAMAGE", () => PlayerData.instance.nailDamage + DebugMod.extraNailDamage, SetNailDamage, "Nail_0",
            customAdd: BindableFunctions.IncreaseNeedleDamage, customRemove: BindableFunctions.DecreaseNeedleDamage);
        nailTile.OnUpdate += () => nailTile.Get<CanvasImage>("Icon").SetImage(UICommon.images[$"Nail_{PlayerData.instance.nailSmithUpgrades}"]);

        static void SetNailDamage(int value)
        {
            int nailUpgrades = Math.Clamp((value - 5) / 4, 0, 4);
            PlayerData.instance.SetInt(nameof(PlayerData.nailSmithUpgrades), nailUpgrades);
            PlayerData.instance.SetInt(nameof(PlayerData.nailDamage), 5 + nailUpgrades * 4);
            DebugMod.extraNailDamage = value - (nailUpgrades * 4 + 5);
            PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
        }
        AppendIncrementTile("HK_UPGRADES_NOTCHES", () => PlayerData.instance.charmSlots,
            value => PlayerData.instance.SetInt(nameof(PlayerData.charmSlots), value), "Charm_Notch", min: 3, max: 11);

        AppendSectionHeader("CATEGORY_MASKSANDSPOOLS");
        AppendTileRow(2);
        AppendIncrementTile("MASKSANDSPOOLS_MASKS", () => PlayerData.instance.maxHealth, SetMaxHealth,
            image: "Inv_Mask", min: 1, max: 10);

        static void SetMaxHealth(int value)
        {
            bool increase = value > PlayerData.instance.maxHealth;
            PlayerData.instance.SetInt(nameof(PlayerData.maxHealth), value);
            PlayerData.instance.SetInt(nameof(PlayerData.maxHealthBase), value);
            if (increase)
            {
                HeroController.instance.MaxHealth();
            }
            else
            {
                PlayerData.instance.health = Math.Min(PlayerData.instance.health, PlayerData.instance.maxHealth);
            }

            HudHelper.RefreshMasks();
        }

        AppendIncrementTile("MASKSANDSPOOLS_SPOOLS", () => PlayerData.instance.MPReserveMax / 33, SetMaxSilk, image: "Inv_Spool",
            max: 3);

        static void SetMaxSilk(int value)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.MPReserveMax), value * 33);
            PlayerData.instance.MPReserve = Math.Min(PlayerData.instance.MPReserve, PlayerData.instance.MPReserveMax);
            HudHelper.RefreshSpool();
        }

        AppendTileRow(2);
        AppendIncrementTile("MASKSANDSPOOLS_MASKSHARDS", () => PlayerData.instance.heartPieces,
            value => PlayerData.instance.SetInt(nameof(PlayerData.heartPieces), value), "Inv_MaskShard", max: 3,
            customAdd: BindableFunctions.GiveMaskShard, customRemove: BindableFunctions.TakeMaskShard);
        AppendIncrementTile("MASKSANDSPOOLS_SPOOLFRAGMENTS", () => PlayerData.instance.vesselFragments,
            value => PlayerData.instance.SetInt(nameof(PlayerData.vesselFragments), value), "Inv_SpoolFragment", max: 2,
            customAdd: BindableFunctions.GiveSpoolFragment, customRemove: BindableFunctions.TakeSpoolFragment);
        AppendTileRow(3);
        AppendIncrementTile("MASKSANDSPOOLS_HEALTH", () => PlayerData.instance.health, SetHealth, image: "Inv_Health",
            min: 1, max: 10);

        static void SetHealth(int value)
        {
            if (!HeroController.instance.cState.dead && GameManager.instance.IsGameplayScene())
            {
                HeroController.instance.AddHealth(value - PlayerData.instance.health);
                HudHelper.RefreshMasks();
            }
        }

        AppendIncrementTile("MASKSANDSPOOLS_SILK", () => (PlayerData.instance.MPCharge + PlayerData.instance.MPReserve) / 33, SetSilk,
            image: "Inv_Silk", max: 6);

        static void SetSilk(int value)
        {
            int soul = value * 33;
            PlayerData.instance.MPCharge = Math.Min(soul, PlayerData.instance.maxMP);
            PlayerData.instance.MPReserve = Math.Min(soul - PlayerData.instance.MPCharge, PlayerData.instance.MPReserveMax);
            HudHelper.RefreshSpool();
        }

        AppendWideTile("MASKSANDSPOOLS_LIFEBLOOD", BuildLifebloodTile, image: "Inv_Lifeblood");

        static void BuildLifebloodTile(CanvasPanel controlRow)
        {
            CanvasButton button = controlRow.Add(new CanvasButton("Button"));
            button.Size = controlRow.Size;
            button.Text.Text = Localization.Get("ITEMS_ADD");
            button.OnClicked += BindableFunctions.Lifeblood;
        }

        AppendSectionHeader("HK_CATEGORY_CHARMS");
        AppendRow(1);
        AppendBasicControl("HK_CHARMS_GIVEALLCHARMS", BindableFunctions.GiveAllCharms);

        // Inventory grid order, from InvCharmBackboard.charmNum
        int[] charmOrder = [
            2, 1, 4, 20, 19, 21, 31, 37, 3, 35,
            23, 24, 25, 33, 14, 15, 32, 18, 13, 6,
            12, 5, 11, 10, 22, 7, 34, 8, 9, 27,
            29, 17, 16, 28, 26, 39, 30, 38, 40, 36,
        ];
        foreach (int charm in charmOrder)
        {
            // Indexed by BindableFunctions.GetCharmState
            string[] stateImages = charm switch
            {
                23 or 24 or 25 => [$"Charm_{charm}", $"Charm_{charm}_Broken", $"Charm_{charm}_Unbreakable"],
                36 => ["Charm_36", "Charm_36_1", "Charm_36_2", "Charm_36_3", "Charm_36_4"],
                40 => ["Charm_40", "Charm_40_2", "Charm_40_3", "Charm_40_4", "Charm_40_5"],
                _ => [$"Charm_{charm}"],
            };

            if (stateImages.Length == 1)
            {
                AppendLabeledTile($"HK_CHARMS_{charm}", () => PlayerData.instance.GetBool($"gotCharm_{charm}"),
                    () => BindableFunctions.ToggleCharm(charm), image: $"Charm_{charm}", includeLabel: false, defaultRowWidth: 10);
            }
            else
            {
                CanvasPanel tile = null;
                tile = AppendLabeledTile($"HK_CHARMS_{charm}",
                    () =>
                    {
                        tile.Get<CanvasImage>("Icon").SetImage(UICommon.images[stateImages[BindableFunctions.GetCharmState(charm)]]);
                        return PlayerData.instance.GetBool($"gotCharm_{charm}");
                    },
                    () => BindableFunctions.CycleCharm(charm, stateImages.Length), image: $"Charm_{charm}", includeLabel: false, defaultRowWidth: 10);
            }
        }

        AppendSectionHeader("CATEGORY_ITEMS");
        AppendItemTile("HK_ITEMS_LANTERN", nameof(PlayerData.hasLantern), "Inv_Lantern");
        AppendItemTile("HK_ITEMS_TRAMPASS", nameof(PlayerData.hasTramPass), "Inv_TramPass");
        AppendLabeledTile("HK_ITEMS_MAPANDQUILL", () => PlayerData.instance.hasQuill, () => {
            bool value = !PlayerData.instance.hasQuill;
            PlayerData.instance.SetBool(nameof(PlayerData.hasQuill), value);
            PlayerData.instance.SetBool(nameof(PlayerData.hasMap), value);
        }, image: "Inv_MapAndQuill");
        AppendItemTile("HK_ITEMS_CITYCREST", nameof(PlayerData.hasCityKey), "Inv_CityKey");
        AppendItemTile("HK_ITEMS_SHOPKEEPERSKEY", nameof(PlayerData.hasSlykey), "Inv_StoreKey");
        AppendItemTile("HK_ITEMS_ELEGANTKEY", nameof(PlayerData.hasWhiteKey), "Inv_WhiteKey");
        AppendItemTile("HK_ITEMS_LOVEKEY", nameof(PlayerData.hasLoveKey), "Inv_LoveKey");
        AppendItemTile("HK_ITEMS_KINGSBRAND", nameof(PlayerData.hasKingsBrand), "Inv_KingsBrand");
        AppendItemTile("HK_ITEMS_DELICATEFLOWER", nameof(PlayerData.hasXunFlower), "Inv_XunFlower");

        AppendSectionHeader("CATEGORY_WORLD");
        AppendRow(1, 1);
        AppendBasicControl("WORLD_ALLMAPS", BindableFunctions.UnlockAllMaps);
        AppendBasicControl("WORLD_ALLFASTTRAVEL", BindableFunctions.UnlockAllFastTravel);
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_DIRTMOUTHSTAG", nameof(PlayerData.openedTown));
        AppendStagToggle("HK_WORLD_CROSSROADSSTAG", nameof(PlayerData.openedCrossroads));
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_GREENPATHSTAG", nameof(PlayerData.openedGreenpath));
        AppendStagToggle("HK_WORLD_QUEENSSTATIONSTAG", nameof(PlayerData.openedFungalWastes));
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_QUEENSGARDENSSTAG", nameof(PlayerData.openedRoyalGardens));
        AppendStagToggle("HK_WORLD_CITYSTOREROOMSSTAG", nameof(PlayerData.openedRuins1));
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_KINGSSTATIONSTAG", nameof(PlayerData.openedRuins2));
        AppendStagToggle("HK_WORLD_RESTINGGROUNDSSTAG", nameof(PlayerData.openedRestingGrounds));
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_DISTANTVILLAGESTAG", nameof(PlayerData.openedDeepnest));
        AppendStagToggle("HK_WORLD_HIDDENSTATIONSTAG", nameof(PlayerData.openedHiddenStation));
        AppendRow(1, 1);
        AppendStagToggle("HK_WORLD_STAGNEST", nameof(PlayerData.openedStagNest));

        void AppendStagToggle(string name, string boolName)
        {
            AppendToggleControl(name, () => PlayerData.instance.GetBool(boolName),
                () => PlayerData.instance.SetBool(boolName, !PlayerData.instance.GetBool(boolName)));
        }

        AppendSectionHeader("CATEGORY_CONSUMABLES");
        AppendTileRow(2);
        AppendIncrementTile(
            "HK_CONSUMABLES_GEO",
            () => PlayerData.instance.geo,
            value => HeroController.instance.AddGeo(value - PlayerData.instance.geo),
            image: "Inv_Geo",
            step: 100
        );
        AppendIncrementTile(
            "HK_CONSUMABLES_ESSENCE",
            () => PlayerData.instance.dreamOrbs,
            value => PlayerData.instance.SetInt(nameof(PlayerData.dreamOrbs), value),
            image: "Inv_Essence",
            step: 100
        );
        AppendIncrementTile("HK_CONSUMABLES_PALEORE", () => PlayerData.instance.ore,
            value => PlayerData.instance.SetInt(nameof(PlayerData.ore), value), image: "Inv_Ore");
        AppendIncrementTile("HK_CONSUMABLES_SIMPLEKEY", () => PlayerData.instance.simpleKeys,
            value => PlayerData.instance.SetInt(nameof(PlayerData.simpleKeys), value), image: "Inv_SimpleKey");
        AppendIncrementTile("HK_CONSUMABLES_RANCIDEGG", () => PlayerData.instance.rancidEggs,
            value => PlayerData.instance.SetInt(nameof(PlayerData.rancidEggs), value), image: "Inv_RancidEgg");

        AddTab("MAINPANEL_TAB_KEYBINDS");

        Dictionary<string, List<BindAction>> keybindData = [];
        foreach (string category in keybindCategoryOrder)
        {
            keybindData.Add(category, []);
        }

        foreach (BindAction action in DebugMod.bindActions.Values)
        {
            if (!keybindData.ContainsKey(action.Category))
            {
                keybindCategoryOrder.Add(action.Category);
                keybindData.Add(action.Category, []);
            }
            keybindData[action.Category].Add(action);
        }

        foreach (string category in keybindCategoryOrder)
        {
            CanvasText header = AppendSectionHeader(category);
            header.FontSize = KeybindHeaderFontSize;
            header.Alignment = TextAnchor.MiddleLeft;

            foreach (BindAction action in keybindData[category])
            {
                using PanelBuilder builder = new(currentTab.AppendFixed(new CanvasPanel(action.Name), ListingHeight));
                builder.Horizontal = true;

                CanvasText keybindName = builder.AppendFlex(new CanvasText("KeybindName"));
                keybindName.Text = action.LocalizeName();
                keybindName.Alignment = TextAnchor.MiddleLeft;

                CanvasText keycode = builder.AppendFlex(new CanvasText("Keycode"));
                keycode.Alignment = TextAnchor.MiddleLeft;
                keycode.Text = KeybindDialog.GetKeycodeText(action.Name);
                DebugMod.bindUpdated += (name, _) => UpdateKeycodeText(name);
                KeybindManager.RebindTargetChanged += UpdateKeycodeText;

                CanvasButton edit = builder.AppendSquare(new CanvasButton("Edit"));
                edit.ImageOnly(UICommon.images["IconDotCircled"]);
                edit.OnClicked += () => KeybindManager.StartRebind(action.Name);

                builder.AppendPadding(UICommon.Margin);

                CanvasButton clear = builder.AppendSquare(new CanvasButton("Clear"));
                clear.ImageOnly(UICommon.images["IconX"]);
                clear.OnClicked += () => DebugMod.UpdateBind(action.Name, null);

                builder.AppendPadding(UICommon.Margin);

                CanvasButton run = builder.AppendSquare(new CanvasButton("Run"));
                run.ImageOnly(UICommon.images["IconRun"]);
                run.OnClicked += () => KeybindManager.EmulatePress(action.Name);
                run.OnReleased += () => KeybindManager.EmulateRelease(action.Name);

                void UpdateKeycodeText(string name)
                {
                    if (name == action.Name)
                    {
                        keycode.Text = KeybindDialog.GetKeycodeText(action.Name);
                    }
                }
            }
        }
        return;

        void AppendItemTile(string name, string boolName, string image)
        {
            AppendLabeledTile(name, () => PlayerData.instance.GetBool(boolName),
                () => PlayerData.instance.SetBool(boolName, !PlayerData.instance.GetBool(boolName)), image: image);
        }

        void AppendSpellTile(string name, string image, Func<int> getter, Action<int> setter)
        {
            CanvasPanel tile = AppendIncrementTile(name, getter, value => { setter(value); UpdateHasSpell(); }, $"{image}_1", max: 2);
            tile.OnUpdate += () => tile.Get<CanvasImage>("Icon").SetImage(UICommon.images[$"{image}_{Math.Max(getter(), 1)}"]);
        }

        static void UpdateHasSpell()
        {
            PlayerData pd = PlayerData.instance;
            pd.SetBool(nameof(PlayerData.hasSpell), pd.fireballLevel > 0 || pd.quakeLevel > 0 || pd.screamLevel > 0);
        }
    }

    private static void OpenFolder(string path)
    {
        path = Path.GetFullPath(path); // Make slashes consistent
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            ProcessStartInfo info = new("xdg-open");
            info.ArgumentList.Add(path);
            info.UseShellExecute = false; // required if setting environment variables
            info.EnvironmentVariables.Remove("LD_PRELOAD");
            Process.Start(info);
            return;
        }

        // Detect running under proton based on path, use parent system's file browser if so
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && Application.persistentDataPath.StartsWith("C:/users/steamuser/"))
        {
            ProcessStartInfo info = new("winebrowser") { Arguments = $"\"{path}\"", UseShellExecute = false };
            Process.Start(info);
            return;
        }

        Process.Start(path);
    }

    private PanelBuilder AddTab(string name)
    {
        CanvasPanel tab = Add(new CanvasPanel(name));
        tab.LocalPosition = new Vector2(0, TabButtonHeight - UICommon.BORDER_THICKNESS);
        tab.Size = new Vector2(UICommon.RightSideWidth, UICommon.MainPanelHeight - tab.LocalPosition.y);
        tab.CollapseMode = CollapseMode.Deny;
        UICommon.AddBackground(tab);
        tabs.Add(tab);

        CanvasScrollView scrollView = tab.Add(new CanvasScrollView("ScrollView"));
        scrollView.LocalPosition = new Vector2(tab.ContentMargin(), tab.ContentMargin());
        scrollView.Size = new Vector2(tab.Size.x - tab.ContentMargin() * 2 - UICommon.Margin - ScrollbarWidth,
            tab.Size.y - tab.ContentMargin() * 2);

        CanvasScrollbar scrollbar = tab.Add(new CanvasScrollbar("Scrollbar"));
        scrollbar.LocalPosition = new Vector2(tab.ContentMargin() + scrollView.Size.x, tab.ContentMargin(UICommon.Margin));
        scrollbar.Size = new Vector2(ScrollbarWidth, tab.Size.y - tab.ContentMargin(UICommon.Margin) * 2);
        scrollbar.ScrollView = scrollView;

        CanvasPanel panel = scrollView.SetContent(new CanvasPanel("Panel"));
        panel.Size = scrollView.Size;

        PanelBuilder builder = new(panel);
        builder.DynamicLength = true;
        builder.Padding = UICommon.Margin;

        currentTab?.Build();
        currentTab = builder;
        rowCounter = 0;
        return builder;
    }

    private void SetupRow(CanvasPanel row, params int[] widths)
    {
        int totalWidth = (int)row.Size.x;
        int widthUnits = widths.Sum();
        int singleWidth = (totalWidth - UICommon.Margin * (widthUnits - 1)) / widthUnits;

        if (widthUnits != lastRowCount || rowIndex != widths.Length)
        {
            int[] lastPositions = rowPositions;
            int[] lastWidths = rowWidths;

            int x = 0;
            rowPositions = new int[widths.Length];
            rowWidths = new int[widths.Length];
            for (int i = 0; i < widths.Length; i++)
            {
                rowPositions[i] = x;
                rowWidths[i] = singleWidth * widths[i] + UICommon.Margin * (widths[i] - 1);
                x += rowWidths[i] + UICommon.Margin;
            }

            rowWidths[widths.Length - 1] = totalWidth - rowPositions[widths.Length - 1];

            if (lastRowCount > 1 && widthUnits > lastRowCount && widthUnits % lastRowCount == 0)
            {
                // Make sure this row's margins line up properly with the previous row's margins
                // (This is a horrible way to do this lmao)

                int factor = widthUnits / lastRowCount;

                for (int i = 0; i < lastRowCount; i++)
                {
                    int j = (i + 1) * factor - 1;
                    int lastX = lastPositions[i] + lastWidths[i];
                    int curX = rowPositions[j] + rowWidths[j];

                    if (lastX != curX)
                    {
                        rowWidths[j] += lastX - curX;
                        for (int k = j + 1; k < widths.Length; k++)
                        {
                            rowPositions[k] += lastX - curX;
                        }
                    }
                }

                rowWidths[widths.Length - 1] = totalWidth - rowPositions[widths.Length - 1];
            }
        }

        currentRow = row;
        rowCounter++;
        rowIndex = 0;
        lastRowCount = widthUnits;
    }

    private void ResetRow()
    {
        currentRow = null;
    }

    private CanvasPanel AppendRow(params int[] widths)
    {
        CanvasPanel row = currentTab.AppendFixed(new CanvasPanel(rowCounter.ToString()), UICommon.ControlHeight);
        row.CollapseMode = CollapseMode.AllowNoRenaming;

        SetupRow(row, widths);

        return row;
    }

    private CanvasPanel AppendTileRow(int count)
    {
        CanvasPanel row = currentTab.AppendLazy(new CanvasPanel(rowCounter.ToString()));
        row.CollapseMode = CollapseMode.AllowNoRenaming;

        SetupRow(row, Enumerable.Repeat(1, count).ToArray());

        return row;
    }

    private CanvasText AppendSectionHeader(string name)
    {
        currentTab.AppendPadding(SectionEndPadding);

        CanvasText text = currentTab.AppendFixed(new CanvasText(name), SectionHeaderHeight);
        text.Text = Localization.Get(name);
        text.Font = UICommon.trajanBold;
        text.FontSize = SectionHeaderFontSize;
        text.Alignment = TextAnchor.MiddleCenter;

        ResetRow();
        lastRowCount = 0;

        return text;
    }

    private CanvasText AppendSubheading(string name)
    {
        currentTab.AppendPadding(UICommon.ScaleHeight(2));
        
        CanvasText text = currentTab.AppendFixed(new CanvasText(name), SubheaderFontSize);
        text.Text = Localization.Get(name);
        text.Font = UICommon.trajanBold;
        text.FontSize = SubheaderFontSize;
        text.Alignment = TextAnchor.UpperCenter;

        ResetRow();
        lastRowCount = 0;

        return text;
    }

    private CanvasPanel AppendRowElement(string name)
    {
        CanvasPanel panel = currentRow.Add(new CanvasPanel(name));
        panel.LocalPosition = new Vector2(rowPositions[rowIndex], 0);
        panel.Size = new Vector2(rowWidths[rowIndex], currentRow.Size.y);

        rowIndex++;
        if (rowIndex == rowPositions.Length)
        {
            ResetRow();
        }

        return panel;
    }

    private CanvasPanel AppendButtonControl(string name, Action effect, Action<CanvasButton> update)
    {
        currentRow ??= AppendRow(1);

        CanvasPanel controlPanel = AppendRowElement(name);

        PanelBuilder control = new(controlPanel);
        control.Horizontal = true;

        CanvasButton button = control.AppendFlex(new CanvasButton("Button"));
        button.Text.Text = Localization.Get(name);

        button.OnClicked += () =>
        {
            try
            {
                effect();
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error clicking button {button.GetQualifiedName()}: {e}");
            }
        };

        if (update != null)
        {
            button.OnUpdate += () => update(button);
        }

        if (DebugMod.bindsByMethod.TryGetValue(effect.Method, out BindAction action))
        {
            UICommon.AppendKeybindButton(control, action);
        }

        control.Build();

        return controlPanel;
    }

    private CanvasPanel AppendBasicControl(string name, Action effect) => AppendButtonControl(name, effect, null);

    private CanvasPanel AppendToggleControl(string name, Func<bool> getter, Action effect)
    {
        return AppendButtonControl(name, effect, button =>
        {
            button.Toggled = getter();
        });
    }

    private CanvasPanel AppendHoldControl(string name, Func<bool> getter, Action<KeybindEvent> effect)
    {
        currentRow ??= AppendRow(1);

        CanvasPanel controlPanel = AppendRowElement(name);

        PanelBuilder control = new(controlPanel);
        control.Horizontal = true;

        CanvasButton button = control.AppendFlex(new CanvasButton("Button"));
        button.Text.Text = Localization.Get(name);

        button.OnClicked += () =>
        {
            try
            {
                effect(KeybindEvent.Press);
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error clicking button {button.GetQualifiedName()}: {e}");
            }
        };

        button.OnReleased += () =>
        {
            try
            {
                effect(KeybindEvent.Release);
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error releasing button {button.GetQualifiedName()}: {e}");
            }
        };

        button.OnUpdate += () => button.Toggled = getter();

        if (DebugMod.bindsByMethod.TryGetValue(effect.Method, out BindAction action))
        {
            UICommon.AppendKeybindButton(control, action);
        }

        control.Build();

        return controlPanel;
    }

    private CanvasPanel AppendNumericControl(string name, Func<float> getter, float defaultValue, Action<float> setter, Action increase,
        Action decrease, Action reset)
    {
        currentRow ??= AppendRow(1);

        CanvasPanel controlPanel = AppendRowElement(name);

        PanelBuilder control = new(controlPanel);
        control.Horizontal = true;
        control.InnerPadding = -UICommon.BORDER_THICKNESS;

        CanvasButton label = control.AppendFlex(new CanvasButton("Label"));
        label.Text.Text = Localization.Get(name);
        label.RemoveHoverBorder();
        label.OnUpdate += () => label.SetImage(Mathf.Approximately(getter(), defaultValue) ? UICommon.panelBG : UICommon.panelStrongBG);

        List<BindAction> actions = [];
        BindAction action;

        if (DebugMod.bindsByMethod.TryGetValue(increase.Method, out action))
        {
            actions.Add(action);
        }

        if (DebugMod.bindsByMethod.TryGetValue(decrease.Method, out action))
        {
            actions.Add(action);
        }

        if (DebugMod.bindsByMethod.TryGetValue(reset.Method, out action))
        {
            actions.Add(action);
        }

        if (actions.Count > 0)
        {
            control.AppendPadding(-control.InnerPadding * 2);
            UICommon.AppendKeybindButton(control, actions.ToArray());
        }

        int connecterLength = UICommon.ScaleWidth(70);

        control.AppendPadding(-control.InnerPadding * 2);
        CanvasPanel connectorPanel = control.AppendFixed(new CanvasPanel("Connector1"), connecterLength);
        connectorPanel.CollapseMode = CollapseMode.Deny;
        CanvasBorder connector = connectorPanel.Add(new CanvasBorder("Border"));
        connector.LocalPosition = new Vector2(0f, (int)(control.ChildBreadth() / 2f));
        connector.Sides = BorderSides.TOP;

        CanvasButton decButton = control.AppendSquare(new CanvasButton("Decrease"));
        decButton.SetImage(UICommon.images["IconMinusMin"]);
        decButton.RemoveText();
        decButton.OnClicked += decrease;

        CanvasButton button = control.AppendFlex(new CanvasButton("Button"));
        button.SetImage(UICommon.clearBG);
        button.Border.Sides &= ~BorderSides.LEFT;

        CanvasTextField textField = button.SetTextField();
        textField.OnUpdate += () => textField.UpdateDefaultText(getter().ToString(CultureInfo.CurrentCulture));
        textField.OnSubmit += text =>
        {
            if (float.TryParse(text, out float f))
            {
                setter(f);
            }
        };

        CanvasButton incButton = control.AppendSquare(new CanvasButton("Increase"));
        incButton.SetImage(UICommon.images["IconPlusMin"]);
        incButton.RemoveText();
        incButton.OnClicked += increase;
        incButton.Border.Sides &= ~BorderSides.LEFT;

        control.AppendPadding(-control.InnerPadding * 2);
        connectorPanel = control.AppendFixed(new CanvasPanel("Connector2"), connecterLength);
        connectorPanel.CollapseMode = CollapseMode.Deny;
        connector = connectorPanel.Add(new CanvasBorder("Border"));
        connector.LocalPosition = new Vector2(0f, (int)(control.ChildBreadth() / 2f));
        connector.Sides = BorderSides.TOP;

        CanvasPanel resetContainer = control.AppendSquare(new CanvasPanel("Reset"));
        resetContainer.CollapseMode = CollapseMode.Deny;
        UICommon.AddBackground(resetContainer);

        CanvasButton resetButton = resetContainer.Add(new CanvasButton("Button"));
        resetButton.Size = resetContainer.Size;
        resetButton.SetImage(UICommon.images["IconReset"]);
        resetButton.RemoveText();
        resetButton.OnClicked += reset;

        control.Build();
        return controlPanel;
    }

    private CanvasPanel AppendLabeledTile(string name, Func<bool> getter, Action effect, string image = "IconX", bool includeLabel = true, int defaultRowWidth = 5)
    {
        CanvasPanel row = currentRow ?? AppendTileRow(defaultRowWidth);

        CanvasPanel tile = AppendRowElement(name);
        tile.CollapseMode = CollapseMode.Deny;

        CanvasButton button = tile.Add(new CanvasButton("Button"));
        button.OnUpdate += () => button.Toggled = getter();
        button.OnClicked += effect;

        PanelBuilder builder = new(tile);
        // Adding the divide by 2 magically makes the text line up properly
        builder.Padding = UICommon.Margin / 2f;
        builder.DynamicLength = true;

        // Effectively AppendSquare() but ensures the last tile in a row isn't longer than the others
        CanvasImage icon = builder.AppendFixed(new CanvasImage("Icon"), rowWidths[0] - builder.OuterPadding * 2);
        icon.SetImage(UICommon.images[image]);

        if (includeLabel)
        {
            CanvasText label = builder.AppendFixed(new CanvasText("Label"), ListingHeight * 2);
            label.Alignment = TextAnchor.MiddleCenter;
            label.Text = Localization.Get(name);
        }

        builder.Build();

        button.Size = tile.Size;
        row.Size = new Vector2(row.Size.x, Mathf.Max(row.Size.y, tile.Size.y));

        return tile;
    }

    private CanvasPanel AppendWideTile(string name, Action<CanvasPanel> controlBuilder, string image)
    {
        CanvasPanel row = currentRow ?? AppendTileRow(2);

        // Image gets 1/3 of the tile and determines the tile height
        int imageWidth = rowWidths[0] / 3;

        CanvasPanel tile = AppendRowElement(name);
        tile.CollapseMode = CollapseMode.Deny;
        UICommon.AddBackground(tile);

        tile.Size = new Vector2(tile.Size.x, imageWidth + UICommon.Margin * 2);

        PanelBuilder builder = new(tile);
        builder.Horizontal = true;
        builder.InnerPadding = UICommon.Margin;
        builder.OuterPadding = tile.ContentMargin(UICommon.Margin);

        Texture2D texture = UICommon.images.GetValueOrDefault(image);
        if (!texture) texture = UICommon.images["IconX"];
        CanvasImage icon = builder.AppendSquare(new CanvasImage("Icon"));
        icon.SetImage(texture);

        PanelBuilder containerBuilder = new(builder.AppendFlex(new CanvasPanel("Container")));

        containerBuilder.AppendFlexPadding();

        var labelHeight = rowWidths.Length > 2 ? ListingHeight : ListingHeight * 2;

        CanvasText label = containerBuilder.AppendFixed(new CanvasText("Label"), labelHeight);
        label.Alignment = TextAnchor.MiddleCenter;
        label.Text = Localization.Get(name);

        containerBuilder.AppendFlexPadding();
        containerBuilder.AppendPadding(UICommon.Margin); // Evens spacing between tile border and control row border

        var controlHeight = rowWidths.Length > 2 ? UICommon.ScaleHeight(20) : UICommon.ControlHeight;

        CanvasPanel controlRow = containerBuilder.AppendFixed(new CanvasPanel("ControlRow"), controlHeight);

        builder.Build();
        containerBuilder.Build();
        controlBuilder(controlRow);

        row.Size = new Vector2(row.Size.x, Mathf.Max(row.Size.y, tile.Size.y));

        return tile;
    }

    private CanvasPanel AppendIncrementTile(string name, Func<int> getter, Action<int> setter, string image = "IconX",
        Action customAdd = null, Action customRemove = null, int step = 1, int min = 0, int max = int.MaxValue, bool wrap = false)
    {
        void Builder(CanvasPanel controlRow)
        {
            PanelBuilder controlBuilder = new(controlRow) { Horizontal = true, InnerPadding = -UICommon.BORDER_THICKNESS };

            void ValueUpdate(int value)
            {
                if (value < min)
                {
                    value = wrap ? max : min;
                }

                if (value > max)
                {
                    value = wrap ? min : max;
                }

                setter(value);
            }

            var decButton = controlBuilder.AppendSquare(new CanvasButton("Decrement"));
            decButton.SetImage(UICommon.images["IconMinusMin"]);
            decButton.RemoveText();
            decButton.OnClicked += customRemove ?? (() => ValueUpdate(getter() - step));

            var valueButton = controlBuilder.AppendFlex(new CanvasButton("Value"));
            valueButton.SetImage(UICommon.clearBG);
            valueButton.Border.Sides &= ~BorderSides.LEFT;

            var textField = valueButton.SetTextField();
            textField.OnUpdate += () => textField.UpdateDefaultText(getter().ToString());
            textField.OnSubmit += text =>
            {
                if (!int.TryParse(text, out int value))
                {
                    return;
                }

                // Always clamp text input instead of wrapping
                if (value < min) value = min;
                if (value > max) value = max;

                setter(value);
            };

            var incButton = controlBuilder.AppendSquare(new CanvasButton("Increment"));
            incButton.SetImage(UICommon.images["IconPlusMin"]);
            incButton.RemoveText();
            incButton.OnClicked += customAdd ?? (() => ValueUpdate(getter() + step));
            incButton.Border.Sides &= ~BorderSides.LEFT;

            controlBuilder.Build();
        }

        return AppendWideTile(name, Builder, image);
    }

    public override void Build()
    {
        currentTab?.Build();

        float tabButtonWidth = (Size.x - UICommon.Margin * (tabs.Count - 1)) / tabs.Count;

        foreach (CanvasPanel tab in tabs)
        {
            // Created after the tabs themselves so they get input priority over offscreen controls
            CanvasButton button = Add(new CanvasButton($"{tab.Name}TabButton"));
            button.Size = new Vector2(tabButtonWidth, TabButtonHeight);
            button.SetImage(UICommon.panelBG);
            button.Text.Text = Localization.Get(tab.Name);
            button.OnClicked += () => DebugMod.settings.MainPanelCurrentTab = tab.Name;
            button.OnUpdate += () => button.Toggled = DebugMod.settings.MainPanelCurrentTab == tab.Name;
            tabButtons.Add(button);
        }

        LayoutTabsNormal();

        base.Build();
    }

    internal void LayoutTabsNormal()
    {
        float tabX = 0;

        foreach (CanvasButton button in tabButtons)
        {
            button.LocalPosition = new Vector2(tabX, 0);
            tabX += button.Size.x + UICommon.Margin;
        }
    }

    internal void LayoutTabsSide(float offset)
    {
        float tabY = offset;

        foreach (CanvasButton button in tabButtons)
        {
            button.LocalPosition = new Vector2(-button.Size.x + UICommon.BORDER_THICKNESS, tabY);
            tabY += button.Size.y + UICommon.Margin;
        }
    }

    private void DoUpdate()
    {
        bool needsReset = true;

        foreach (CanvasPanel tab in tabs)
        {
            if (DebugMod.settings.MainPanelCurrentTab == tab.Name)
            {
                tab.ActiveSelf = true;
                needsReset = false;
            }
            else
            {
                tab.ActiveSelf = false;
            }
        }

        if (needsReset)
        {
            DebugMod.settings.MainPanelCurrentTab = tabs[0].Name;
            tabs[0].ActiveSelf = true;
        }
    }
}
