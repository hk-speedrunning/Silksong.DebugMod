using DebugMod.Fights;
using DebugMod.Helpers;
using DebugMod.Hitbox;
using DebugMod.Interop;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.SaveStates;
using DebugMod.UI;
using DebugMod.UI.Canvas;
using DebugMod.UI.CommandPalette;
using DebugMod.UI.Dialogs;
using System;
using System.Drawing;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DebugMod;

public class GUIController : MonoBehaviour
{
    public Vector3 hazardLocation;
    public string respawnSceneWatch;
    internal static readonly HitboxViewer hitboxes = new();
    private Size resolution;
    internal LanguageCode language;
    private bool benchwarpShifted;

    private float? lastRescale;
    private const float RebuildDelay = 0.1f;

    public GameObject canvas;

    private static GUIController _instance;

    public static GUIController Instance
    {
        get
        {
            if (!_instance)
            {
                DebugMod.Log("Creating new GUIController");

                GameObject go = new("GUIController");
                _instance = go.AddComponent<GUIController>();
                DontDestroyOnLoad(go);
            }

            return _instance;
        }
    }

    public static void Unload()
    {
        hitboxes.Unload();
        CommandPaletteController.Unload();
        FightMenu.Unload();

        if (_instance)
        {
            if (_instance.canvas) Destroy(_instance.canvas);
            Destroy(_instance.gameObject);
            _instance = null;
        }
    }

    /// <summary>
    /// If this returns true, all DebugMod UI elements will be hidden.
    /// </summary>
    public static bool ForceHideUI()
    {
        if (DebugMod.GM.IsNonGameplayScene())
        {
            return true;
        }

        // UI can be shown while loading, but it creates a weird visual glitch
        // where the UI is rendered twice and it looks bad, so disable it
        if (SaveState.loadingSavestate != null)
        {
            return true;
        }

        return false;
    }

    public void Awake()
    {
        hazardLocation = PlayerData.instance.hazardRespawnLocation;
        respawnSceneWatch = PlayerData.instance.respawnScene;
    }

    public void BuildMenus()
    {
        try
        {
            CommandPaletteController.Unload();
            resolution = new Size(Screen.width, Screen.height);
            language = GetLanguage();
            benchwarpShifted = false;

            if (canvas)
            {
                foreach (EnemyHandle handle in EnemiesPanel.enemyPool)
                {
                    handle.DestroyUI();
                }

                Destroy(canvas);
                CanvasNode.allNodes.Clear();
            }

            canvas = new GameObject("DebugModCanvas");
            canvas.SetActive(false);

            canvas.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.AddComponent<GraphicRaycaster>();

            RectTransform rt = canvas.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(Screen.width, Screen.height);

            DontDestroyOnLoad(canvas);

            CommandPaletteController.Build();
            FightMenu.Build();

            MainPanel.BuildPanel();
            EnemiesPanel.BuildPanel();
            ConsolePanel.BuildPanel();
            InfoPanel.BuildPanel();
            SaveStatesPanel.BuildPanel();

            CanvasButton.BuildHoverBorder();
            KeybindDialog.BuildPanel();
            ConfirmDialog.BuildPanel();
            DropdownDialog.BuildPanel();
            ImportPackDialog.BuildPanel();
            ExportPackDialog.BuildPanel();

            DebugMod.LogDebug("UI built");
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Error building UI: {e}");
        }
    }

    private LanguageCode GetLanguage()
    {
        if (InteropHelper.IsModInstalled(InteropHelper.I18NModId, "1.1.0"))
        {
            return I18NInterop.GetLanguage();
        }
        else
        {
            return Language.CurrentLanguage();
        }
    }

    public void Update()
    {
        if (DebugMod.GM == null) return;

        Profiler.NewFrame();

        if (!resolution.IsEmpty && (resolution.Width != Screen.width || resolution.Height != Screen.height))
        {
            resolution = new Size(Screen.width, Screen.height);
            lastRescale = Time.realtimeSinceStartup;
        }

        if (lastRescale != null && Time.realtimeSinceStartup > lastRescale + RebuildDelay)
        {
            DebugMod.LogDebug($"Resize complete, rebuilding for new resolution ({Screen.width}, {Screen.height})");
            lastRescale = null;
            BuildMenus();
        }

        // Move out of the way of benchwarp if it's installed
        if (InteropHelper.IsModInstalled(InteropHelper.BenchwarpModId))
        {
            // Could also check if the benchwarp GUI object is active, but there is no easy and fast way to find the object
            bool benchwarpActive = GameManager.instance.IsGamePaused() && !GameManager.instance.IsNonGameplayScene();

            if (benchwarpActive != benchwarpShifted)
            {
                benchwarpShifted = benchwarpActive;
                int shiftDistance = UICommon.ScaleHeight(50);

                if (benchwarpShifted)
                {
                    MainPanel.Instance.LayoutTabsSide(shiftDistance);
                    SaveStatesPanel.Instance.LocalPosition += new Vector2(0f, shiftDistance);
                }
                else
                {
                    MainPanel.Instance.LayoutTabsNormal();
                    SaveStatesPanel.Instance.LocalPosition -= new Vector2(0f, shiftDistance);
                }
            }
        }

        if (ForceHideUI())
        {
            canvas.SetActive(false);
        }
        else
        {
            canvas.SetActive(true);
            MainPanel.Instance?.ActiveSelf = DebugMod.settings.MainPanelVisible;
            EnemiesPanel.Instance?.ActiveSelf = DebugMod.settings.EnemiesPanelVisible;
            ConsolePanel.Instance?.ActiveSelf = DebugMod.settings.ConsoleVisible;
            InfoPanel.Instance?.ActiveSelf = DebugMod.settings.InfoPanelVisible;
            SaveStatesPanel.Instance?.ActiveSelf = SaveStatesPanel.ShouldBeVisible;

            // Update all nodes, skipping over disabled nodes
            for (int i = 0; i < CanvasNode.allNodes.Count;)
            {
                CanvasNode node = CanvasNode.allNodes[i];
                if (node.ActiveSelf)
                {
                    node.Update();
                    i++;
                }
                else
                {
                    i += node.childCount;
                }
            }
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected && selected.GetComponent<NodeRef>() && !selected.GetComponent<InputField>())
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (DebugMod.GetSceneName() == "Menu_Title") return;

        LanguageCode currentLanguage = GetLanguage();
        if (language != currentLanguage)
        {
            DebugMod.LogDebug($"Detected language change from {language} to {currentLanguage}, rebuilding UI");
            BuildMenus();
        }

        KeybindManager.HandleKeybinds(textInputActive: CanvasTextField.AnyFieldFocused || CommandPaletteController.IsOpen);

        if (DebugMod.infiniteSilk
            && PlayerData.instance.silk < PlayerData.instance.silkMax
            && PlayerData.instance.health > 0
            && HeroController.instance != null
            && !HeroController.instance.cState.dead
            && GameManager.instance.IsGameplayScene())
        {
            PlayerData.instance.silk = PlayerData.instance.silkMax;
            HeroController.instance.AddSilk(1, false);
        }

        if (DebugMod.infiniteTools && ToolItemManager.Instance && ToolItemManager.Instance.toolItems)
        {
            foreach (ToolItem tool in ToolItemManager.Instance.toolItems)
            {
                if (tool)
                {
                    ToolItemsData.Data data = tool.SavedData;
                    int oldAmount = data.AmountLeft;
                    data.AmountLeft = ToolItemManager.GetToolStorageAmount(tool);
                    tool.SavedData = data;

                    AttackToolBinding? binding = ToolItemManager.GetAttackToolBinding(tool);
                    if (binding.HasValue && oldAmount != data.AmountLeft)
                    {
                        ToolItemManager.ReportBoundAttackToolUpdated(binding.Value);
                    }
                }
            }
        }

        if (DebugMod.Invincible && PlayerData.instance != null)
        {
            PlayerData.instance.isInvincible = true;
        }

        if (DebugMod.noclip)
        {
            Vector3 offset = Vector3.zero;
            float baseSpeed = KeybindManager.IsHeld("CHEATS_NOCLIPSPEEDINCREASE") ? 40f : 20f;
            float distance = baseSpeed * DebugMod.settings.NoClipSpeedModifier * Time.deltaTime;

            if (DebugMod.IH.inputActions.Left.IsPressed)
            {
                offset += Vector3.left * distance;
            }

            if (DebugMod.IH.inputActions.Right.IsPressed)
            {
                offset += Vector3.right * distance;
            }

            if (DebugMod.IH.inputActions.Up.IsPressed)
            {
                offset += Vector3.up * distance;
            }

            if (DebugMod.IH.inputActions.Down.IsPressed)
            {
                offset += Vector3.down * distance;
            }

            DebugMod.noclipPos += offset;

            if (HeroController.instance.transitionState == GlobalEnums.HeroTransitionState.WAITING_TO_TRANSITION && SaveState.loadingSavestate == null)
            {
                DebugMod.RefKnight.transform.position = DebugMod.noclipPos;
                DebugMod.RefKnight.GetComponent<Rigidbody2D>().constraints |= RigidbodyConstraints2D.FreezePosition;
            }
            else
            {
                DebugMod.noclipPos = DebugMod.RefKnight.transform.position;
                DebugMod.RefKnight.GetComponent<Rigidbody2D>().constraints &= ~RigidbodyConstraints2D.FreezePosition;
            }

            // Noclip causes issues with water (OnTriggerExit2D gets skipped, causing you to swim in air and other weirdness)
            SurfaceWaterRegion insideRegion = HeroController.instance.GetComponent<HeroWaterController>().SafeInsideRegion;
            if (insideRegion)
            {
                insideRegion.OnTriggerExit2D(HeroController.instance.GetComponent<BoxCollider2D>());
            }
        }

        if (DebugMod.heroColliderDisabled)
        {
            HeroBox.Inactive = true;
        }

        if (DebugMod.cameraFollow)
        {
            DebugMod.RefCamera.isGameplayScene = false;
            DebugMod.RefCamera.SnapTo(DebugMod.RefKnight.transform.position.x, DebugMod.RefKnight.transform.position.y);
        }

        if (PlayerData.instance.hazardRespawnLocation != hazardLocation)
        {
            hazardLocation = PlayerData.instance.hazardRespawnLocation;
            DebugMod.LogConsole($"Hazard respawn location updated: {hazardLocation}");
        }
        if (respawnSceneWatch != PlayerData.instance.respawnScene)
        {
            respawnSceneWatch = PlayerData.instance.respawnScene;
            DebugMod.LogConsole("Save respawn updated:");
            DebugMod.LogConsole($"\tNew Scene: {PlayerData.instance.respawnScene}");
            DebugMod.LogConsole($"\tMap zone: {GameManager.instance.GetCurrentMapZone()}");
            DebugMod.LogConsole($"\tRespawn marker: {PlayerData.instance.respawnMarkerName}");
        }
        if (HitboxViewer.State != DebugMod.settings.ShowHitBoxes)
        {
            if (DebugMod.settings.ShowHitBoxes != 0)
            {
                hitboxes.Load();
            }
            else if (HitboxViewer.State != 0 && DebugMod.settings.ShowHitBoxes == 0)
            {
                hitboxes.Unload();
            }
        }
    }
}
