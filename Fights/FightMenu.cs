using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.UI;
using DebugMod.UI.Canvas;
using DebugMod.UI.CommandPalette;
using InControl;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace DebugMod.Fights;

/// <summary>
/// Asks the player what to do after a fight was won or lost, and can be used with a gamepad, the keyboard and the mouse.
/// The game is frozen while it is open. It is closed by the savestate load that a choice leads to, not by the choice itself,
/// so that the game never runs in between, and the player can choose again if the load is refused.
/// </summary>
internal sealed class FightMenu : MonoBehaviour
{
    private const int MAX_VISIBLE_ROWS = 12;
    private const int CONTEXT_ROWS = 1;

    // The player can still be pressing buttons for the fight when this opens
    private const float OPEN_DELAY = 0.5f;
    // Long enough for a held button to be seen again after the game's input was disabled
    private const float RESUME_DELAY = 0.1f;

    private const float FIRST_REPEAT_DELAY = 0.4f;
    private const float REPEAT_DELAY = 0.1f;

    private const int MAX_ERRORS = 3;

    // All scale with the height like the text does, so that it always fits
    private static int PanelWidth => UICommon.ScaleHeight(560);
    private static int TitleHeight => UICommon.ScaleHeight(40);
    private static int TitleFontSize => UICommon.ScaleHeight(20);
    private static int RowHeight => UICommon.ScaleHeight(30);
    private static int RowFontSize => UICommon.ScaleHeight(16);

    private static FightMenu instance;

    // Used for both the freeze and the input blocker
    private static readonly object owner = new();

    // Remains true for a moment after the menu was closed
    private static bool blocksInput;

    public static bool IsOpen { get; private set; }

    /// <summary>Whether the cursor has to be visible, which the game otherwise prevents while it is not paused</summary>
    public static bool ShowsCursor { get; private set; }

    // Null while closed, and until the next update after the UI was rebuilt or an error
    private CanvasPanel panel;
    private readonly List<CanvasButton> rows = [];
    private List<(string Text, Action Activate)> entries = [];
    // The list that is shown, null for the first page
    private IReadOnlyList<Fight> fightList;
    private int firstPageIndex;
    private int selectedIndex;
    private int firstVisibleIndex;

    private MethodInfo getMenuAction;
    private object[] menuActionArguments;
    private bool acceptsInput;
    private float acceptInputTime;
    private Vector2Int heldDirection;
    private float nextRepeatTime;
    private int? clickedIndex;
    private bool showHover;
    private int errors;

    #region lifecycle

    /// <summary>Called whenever the UI is built, which destroys the panel of a menu that is open</summary>
    public static void Build()
    {
        if (!instance) instance = GUIController.Instance.gameObject.AddComponent<FightMenu>();

        // An open menu builds a new one with its next update, and keeps its page and selection
        instance.panel = null;
    }

    public static void Unload()
    {
        CloseCompletely();
        if (instance) Destroy(instance);
        instance = null;
    }

    /// <summary>Returns false if the menu can't be shown, then nothing has changed</summary>
    public static bool Open()
    {
        if (IsOpen) return true;

        try
        {
            // Not again after too many errors, as a defeat would otherwise open it over and over
            if (!instance || instance.errors >= MAX_ERRORS || !CanBeOpen()) return false;

            IsOpen = true;
            instance.Show();
            return true;
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Error opening the fight menu: {e}");
            Close();
            return false;
        }
    }

    /// <summary>Safe to call at any time</summary>
    public static void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        ShowsCursor = false;

        // Separately, so that an error in one can't prevent the other. The input follows in Update()
        Try(() => TimeScale.VoteFreeze(owner, false));
        Try(instance.DestroyPanel);

        static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error closing the fight menu: {e}");
            }
        }
    }

    private static void CloseCompletely()
    {
        Close();
        if (blocksInput) SetGameInputBlocked(false);
    }

    /// <summary>Whether there is a fight to choose something for, and nothing else is going on that the menu would get in the way of</summary>
    private static bool CanBeOpen()
    {
        // Loads are refused during a transition, which would never end in a frozen game.
        // The pause menu reacts to the same buttons
        HeroController hero = HeroController.SilentInstance;
        return hero && !hero.cState.transitioning && !GameManager.instance.isPaused
            && FightManager.InArena && !GUIController.ForceHideUI();
    }

    private void Awake()
    {
        // Looked up by name, since the optional parameters can differ between patches
        getMenuAction = typeof(Platform).GetMethods().FirstOrDefault(method =>
            method.Name == nameof(Platform.GetMenuAction)
            && method.GetParameters().FirstOrDefault()?.ParameterType == typeof(HeroActions)
            && method.GetParameters().Skip(1).All(parameter => parameter.HasDefaultValue));
        menuActionArguments = getMenuAction?.GetParameters().Select(parameter => parameter.DefaultValue).ToArray();
    }

    private void OnDestroy()
    {
        if (instance == this) CloseCompletely();
    }

    private void Update()
    {
        if (!blocksInput) return;

        if (!IsOpen)
        {
            // Not before the next frame, as Hornet would otherwise jump when the choice is made with that button
            SetGameInputBlocked(false);
            return;
        }

        try
        {
            if (CanBeOpen()) UpdateMenu();
            else Close();
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Error in the fight menu: {e}");

            // Counted since it was opened, as a choice that fails every time would also keep the player in here
            errors++;
            if (errors >= MAX_ERRORS) Close();
            // Built again with the next update, since it can be incomplete
            else DestroyPanel();
        }
    }

    #endregion

    private void Show()
    {
        errors = 0;
        showHover = false;
        IgnoreInput(OPEN_DELAY);
        ShowPage(null, selected: 0);
        HoldGame();

        try
        {
            StopVibration();
        }
        catch (Exception e)
        {
            DebugMod.LogWarn($"Can't stop the vibration for the fight menu: {e}");
        }
    }

    // Most vibrations are silent in a frozen game, but those in real time can loop for as long as the menu is open.
    // Not inlined, as a method that uses members which do not exist on an older patch can't be called at all
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StopVibration() => VibrationManager.StopAllVibration();

    private void UpdateMenu()
    {
        // Again on every frame, since resetting the time scale also clears this vote
        HoldGame();

        if (panel == null) BuildPanel();

        // Both are in the middle of the screen
        panel.ActiveSelf = !CommandPaletteController.IsOpen;

        // The position does not change while the cursor is locked, so this also reads the same axis as the game
        if (Input.mousePositionDelta != Vector3.zero || Mathf.Abs(Input.GetAxisRaw("mouse x")) > 0.1f)
        {
            ShowsCursor = true;
            showHover = true;
        }

        if (AcceptsInput()) HandleInput();
    }

    private static void HoldGame()
    {
        TimeScale.VoteFreeze(owner, true);
        SetGameInputBlocked(true);
    }

    private static void SetGameInputBlocked(bool shouldBlock)
    {
        blocksInput = shouldBlock;
        HeroController hero = HeroController.SilentInstance;
        if (!hero) return;
        if (shouldBlock) hero.AddInputBlocker(owner);
        else hero.RemoveInputBlocker(owner);
    }

    #region input

    private void IgnoreInput(float duration)
    {
        acceptsInput = false;
        heldDirection = Vector2Int.zero;
        acceptInputTime = Time.unscaledTime + duration;
    }

    /// <summary>Once input is ignored, nothing is accepted until all buttons have been released at the same time</summary>
    private bool AcceptsInput()
    {
        // These use the same keys and buttons. The game's input stays disabled a bit longer than a text field is focused
        if (CommandPaletteController.IsOpen || CanvasTextField.AnyFieldFocused || KeybindManager.RebindTarget != null || !InputManager.enabled)
        {
            IgnoreInput(RESUME_DELAY);
        }

        if (acceptsInput) return true;

        clickedIndex = null;
        acceptsInput = Time.unscaledTime >= acceptInputTime && !IsAnythingPressed(DebugMod.IH.inputActions);
        return false;
    }

    private static bool IsAnythingPressed(HeroActions actions)
    {
        return Input.GetMouseButton(0)
            || actions.Up.IsPressed || actions.Down.IsPressed || actions.Left.IsPressed || actions.Right.IsPressed
            || actions.MenuSubmit.IsPressed || actions.MenuCancel.IsPressed
            || actions.Jump.IsPressed || actions.Attack.IsPressed || actions.Cast.IsPressed;
    }

    // Handles at most one choice, and nothing after it, since that can have closed the menu
    private void HandleInput()
    {
        HeroActions actions = DebugMod.IH.inputActions;

        // Always read, so that a direction which is held during a choice is not taken for a new one afterwards
        Vector2Int direction = ReadDirection(actions);

        if (clickedIndex is int clicked)
        {
            clickedIndex = null;
            Activate(clicked);
            return;
        }

        switch (GetMenuAction(actions))
        {
            case Platform.MenuActions.Submit:
                Activate(selectedIndex);
                return;
            case Platform.MenuActions.Cancel:
                if (fightList != null) ShowPage(null, firstPageIndex);
                return;
        }

        if (direction != Vector2Int.zero)
        {
            // The mouse can still be over another entry
            showHover = false;
            if (direction.y != 0) MoveSelection(direction.y, wrapAround: true);
            else if (fightList != null) MoveSelection(direction.x * rows.Count, wrapAround: false);
        }

        if (!Mathf.Approximately(Input.mouseScrollDelta.y, 0f) && panel.IsMouseOver())
        {
            MoveSelection(Input.mouseScrollDelta.y > 0 ? -1 : 1, wrapAround: false);
        }
    }

    /// <summary>Returns the pressed direction (with y pointing down) once at first, then repeatedly after a delay, otherwise zero</summary>
    private Vector2Int ReadDirection(HeroActions actions)
    {
        Vector2Int direction = Vector2Int.zero;
        if (actions.Down.IsPressed) direction = Vector2Int.up;
        else if (actions.Up.IsPressed) direction = Vector2Int.down;
        // A stick is rarely pushed straight up or down, and passes the threshold for the sides first
        else if (Mathf.Abs(actions.MoveVector.X) > Mathf.Abs(actions.MoveVector.Y))
        {
            if (actions.Right.IsPressed) direction = Vector2Int.right;
            else if (actions.Left.IsPressed) direction = Vector2Int.left;
        }

        bool isNew = direction != heldDirection;
        heldDirection = direction;
        if (!isNew && Time.unscaledTime < nextRepeatTime) return Vector2Int.zero;

        nextRepeatTime = Time.unscaledTime + (isNew ? FIRST_REPEAT_DELAY : REPEAT_DELAY);
        return direction;
    }

    private Platform.MenuActions GetMenuAction(HeroActions actions)
    {
        // Jumping or attacking can be bound to the left mouse button, which already clicks on the entries
        if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)) return Platform.MenuActions.None;

        if (getMenuAction != null)
        {
            menuActionArguments[0] = actions;
            return (Platform.MenuActions)getMenuAction.Invoke(Platform.Current, menuActionArguments);
        }

        if (actions.MenuSubmit.WasPressed) return Platform.MenuActions.Submit;
        return actions.MenuCancel.WasPressed ? Platform.MenuActions.Cancel : Platform.MenuActions.None;
    }

    #endregion

    #region pages

    private void ShowPage(IReadOnlyList<Fight> list, int selected)
    {
        fightList = list;
        selectedIndex = selected;
        firstVisibleIndex = selected - MAX_VISIBLE_ROWS / 2;
        BuildPanel();
    }

    private void ShowFightList(IReadOnlyList<Fight> list)
    {
        firstPageIndex = selectedIndex;

        // The current fight can be in the other list
        int current = list.TakeWhile(fight => fight != FightManager.Current).Count();
        ShowPage(list, current < list.Count ? current : 0);
    }

    private List<(string Text, Action Activate)> GetEntries()
    {
        if (fightList != null)
        {
            return [.. fightList.Select(fight => (fight.Name, (Action)(() => FightManager.Start(fight))))];
        }

        return
        [
            (Localization.Get("FIGHTS_RESTART"), FightManager.Restart),
            (Localization.Get("FIGHTS_CHOOSEBOSS"), () => ShowFightList(BossFightList.All)),
            (Localization.Get("FIGHTS_CHOOSEARENA"), () => ShowFightList(ArenaFightList.All)),
            (Localization.Get("FIGHTS_RETURN"), FightManager.Return)
        ];
    }

    private void Activate(int index)
    {
        selectedIndex = index;
        UpdateRows();
        entries[index].Activate();
    }

    private void MoveSelection(int offset, bool wrapAround)
    {
        selectedIndex = wrapAround
            ? (selectedIndex + offset + entries.Count) % entries.Count
            : Mathf.Clamp(selectedIndex + offset, 0, entries.Count - 1);
        UpdateRows();
    }

    // Built again for every page, as they have a different number of rows
    private void BuildPanel()
    {
        DestroyPanel();
        entries = GetEntries();

        // Set before it is complete, so that it is also destroyed after an error
        panel = new CanvasPanel(nameof(FightMenu)) { Size = new Vector2(PanelWidth, 0) };

        // Not transparent, since the screen can be white at the end of a fight
        UICommon.AddBackground(panel).SetImage(UICommon.dialogBG);

        using (PanelBuilder builder = new(panel))
        {
            builder.DynamicLength = true;
            builder.OuterPadding = panel.ContentMargin(UICommon.Margin);
            builder.InnerPadding = UICommon.Margin;

            CanvasText title = builder.AppendFixed(new CanvasText("Title"), TitleHeight);
            title.Text = FightManager.Current.Name;
            title.Font = UICommon.trajanBold;
            title.FontSize = TitleFontSize;
            title.Alignment = TextAnchor.MiddleCenter;
            title.Overflow = HorizontalWrapMode.Overflow;

            int rowCount = Mathf.Min(entries.Count, MAX_VISIBLE_ROWS);
            for (int i = 0; i < rowCount; i++)
            {
                int row = i;
                CanvasButton button = builder.AppendFixed(new CanvasButton($"Row {i}"), RowHeight);
                button.Text.FontSize = RowFontSize;
                button.ShowHoverBorder = () => showHover;

                // Only noted, since this is called outside of Update()
                button.OnClicked += () => clickedIndex = firstVisibleIndex + row;

                // Marks the selection
                button.Border.Color = UICommon.accentColor;
                button.Border.Thickness = 2;
                button.Border.Sides = BorderSides.LEFT;

                rows.Add(button);
            }
        }

        // Has to be whole numbers or the borders will not render correctly
        panel.LocalPosition = new Vector2((int)((Screen.width - panel.Size.x) / 2f), (int)((Screen.height - panel.Size.y) / 2f));

        UpdateRows();
        panel.Build();
    }

    private void DestroyPanel()
    {
        CanvasPanel oldPanel = panel;
        panel = null;
        rows.Clear();
        oldPanel?.Destroy();
    }

    private void UpdateRows()
    {
        firstVisibleIndex = Mathf.Clamp(firstVisibleIndex, selectedIndex + CONTEXT_ROWS - rows.Count + 1, selectedIndex - CONTEXT_ROWS);
        firstVisibleIndex = Mathf.Clamp(firstVisibleIndex, 0, entries.Count - rows.Count);

        for (int i = 0; i < rows.Count; i++)
        {
            int index = firstVisibleIndex + i;
            rows[i].Text.Text = entries[index].Text;
            rows[i].Toggled = index == selectedIndex;
            rows[i].Border.ActiveSelf = index == selectedIndex;
        }
    }

    #endregion
}