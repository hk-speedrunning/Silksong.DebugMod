using HarmonyLib;
using InControl;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DebugMod.UI.Canvas;

[HarmonyPatch]
public class CanvasTextField : CanvasText
{
    public static bool AnyFieldFocused { get; private set; }

    private InputField inputField;

    private static bool waitingForCloseRelease;

    public bool Clickable { get; set; } = true;
    public bool Persistent { get; set; }

    public event Action<string> OnSubmit;
    public event Action<string> OnValueChanged;

    protected override bool Interactable => true;

    public CanvasTextField(string name) : base(name) { }

    public override void Build()
    {
        base.Build();

        inputField = gameObject.AddComponent<InputField>();
        inputField.textComponent = t;
        inputField.transition = Selectable.Transition.None;
        inputField.enabled = false;

        inputField.onSubmit.AddListener(text =>
        {
            Text = text;

            try
            {
                OnSubmit?.Invoke(text);
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Error submitting text field {GetQualifiedName()}: {e}");
                throw;
            }
        });

        inputField.onEndEdit.AddListener(_ =>
        {
            inputField.enabled = false;
            t.text = Text;
            AnyFieldFocused = false;
            EnableGameInputOnRelease();
        });

        inputField.onValueChanged.AddListener(_ =>
        {
            if (Persistent)
            {
                Text = inputField.text;
            }

            OnValueChanged?.Invoke(inputField.text);
        });

        AddEventTrigger(EventTriggerType.PointerDown, _ =>
        {
            if (Clickable && !IsFocused() && IsMouseOver())
            {
                // For some reason clicking the input field doesn't clear the selection,
                // but I actually prefer it that way
                Activate();
            }
        });
    }

    public void Activate()
    {
        if (inputField)
        {
            inputField.text = t.text;
            inputField.enabled = true;
            inputField.ActivateInputField();
            AnyFieldFocused = true;
            InputManager.enabled = false;

            Color selectionColor = inputField.selectionColor;
            inputField.selectionColor = Color.clear;

            // Move caret to end instead of selecting the entire text
            inputField.StartCoroutine(DeselectRoutine());
            IEnumerator DeselectRoutine()
            {
                yield return null;
                inputField.MoveTextEnd(false);
                inputField.selectionColor = selectionColor;
            }
        }
    }

    public void UpdateDefaultText(string text)
    {
        if (IsFocused())
        {
            return;
        }

        Text = text;
        inputField.text = text;
    }

    public void SetTextWithoutNotify(string text)
    {
        Text = text;
        inputField.SetTextWithoutNotify(text);
        inputField.caretPosition = text.Length;
    }

    public void Deactivate()
    {
        if (!inputField) return;
        inputField.DeactivateInputField();
        inputField.enabled = false;
        AnyFieldFocused = false;
        EnableGameInputOnRelease();
    }

    // Prevent the key that ended editing from reaching the game.
    private static void EnableGameInputOnRelease()
    {
        if (waitingForCloseRelease) return;
        waitingForCloseRelease = true;
        GUIController.Instance.StartCoroutine(Routine());
        return;

        static IEnumerator Routine()
        {
            yield return new WaitWhile(() => Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter));
            waitingForCloseRelease = false;
            if (!AnyFieldFocused) InputManager.enabled = true;
        }
    }

    public bool IsFocused() => inputField && inputField.enabled;

    [HarmonyPatch(typeof(HollowKnightInputModule), nameof(HollowKnightInputModule.ProcessMove))]
    [HarmonyPrefix]
    private static void Prefix(HollowKnightInputModule __instance, ref bool __state)
    {
        __state = __instance.focusOnMouseHover;
        if (AnyFieldFocused) __instance.focusOnMouseHover = false;
    }

    [HarmonyPatch(typeof(HollowKnightInputModule), nameof(HollowKnightInputModule.ProcessMove))]
    [HarmonyPostfix]
    private static void Postfix(HollowKnightInputModule __instance, ref bool __state)
    {
        __instance.focusOnMouseHover = __state;
    }
}