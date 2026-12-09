using DebugMod.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DebugMod.Keybinds;

public static class KeybindManager
{
    private static Binding? keyWarning;
    private static KeyCode pendingModifierKey;
    private static List<(Binding, BindAction)> heldBinds = [];
    private static List<BindAction> emulatedBinds = [];

    internal static event Action<string> RebindTargetChanged;
    internal static string RebindTarget
    {
        get;
        private set
        {
            string old = field;
            if (old == value) return;
            field = value;
            RebindTargetChanged?.Invoke(old);
            RebindTargetChanged?.Invoke(value);
        }
    }

    private static readonly Array allKeyCodes = Enum.GetValues(typeof(KeyCode));

    private static readonly List<KeyCode> unbindableKeys = new List<KeyCode>()
    {
        KeyCode.Mouse0,
        // On macOS, pressing the left command key emits both LeftMeta and LeftWindows, so the latter has to be ignored
        KeyCode.LeftWindows,
        KeyCode.RightWindows,
    };

    internal static void HandleKeybinds(bool textInputActive)
    {
        Modifier modifiers = Modifiers.Held();

        foreach ((Binding binding, BindAction action) in heldBinds)
        {
            if (!binding.IsHeld(modifiers) && !emulatedBinds.Contains(action))
            {
                try
                {
                    action.Invoke(KeybindEvent.Release);
                }
                catch (Exception e)
                {
                    DebugMod.LogError("Error running keybind method " + action.Name + ":\n" + e);
                }
            }
        }

        heldBinds = heldBinds.Where(pair => pair.Item1.IsHeld(modifiers)).ToList();

        foreach ((string bindName, Binding binding) in DebugMod.settings.binds)
        {
            if (bindName == RebindTarget) continue;
            if (textInputActive && binding.IsCapturedByTextField()) continue;

            if (!DebugMod.bindActions.TryGetValue(bindName, out BindAction action)) continue;
            if (DebugMod.KeyBindLock && action.AllowLock) continue;

            bool wasHeld = heldBinds.Contains((binding, action));

            if (!wasHeld && binding.IsDown(modifiers))
            {
                heldBinds.Add((binding, action));

                try
                {
                    action.Invoke(KeybindEvent.Press);
                }
                catch (Exception e)
                {
                    DebugMod.LogError("Error running keybind method " + bindName + ":\n" + e);
                }
            }
        }

        if (RebindTarget != null && !textInputActive)
        {
            HandleRebind(RebindTarget);
        }
    }

    internal static void EmulatePress(string bindName)
    {
        if (DebugMod.bindActions.TryGetValue(bindName, out BindAction action))
        {
            emulatedBinds.Add(action);
            action.Invoke(KeybindEvent.Press);
        }
    }

    internal static void EmulateRelease(string bindName)
    {
        if (DebugMod.bindActions.TryGetValue(bindName, out BindAction action))
        {
            emulatedBinds.Remove(action);
            action.Invoke(KeybindEvent.Release);
        }
    }

    internal static bool IsHeld(string bindName)
    {
        return heldBinds.Any(pair => pair.Item2.Name == bindName)
            || emulatedBinds.Any(action => action.Name == bindName);
    }

    internal static void StartRebind(string bindName)
    {
        RebindTarget = bindName;
        pendingModifierKey = KeyCode.None;
        keyWarning = null;

        heldBinds = heldBinds.Where(pair => pair.Item2.Name != bindName).ToList();
    }

    internal static void CancelRebind(string bindName)
    {
        if (RebindTarget == bindName) RebindTarget = null;
    }

    private static void HandleRebind(string bindName)
    {
        Modifier held = Modifiers.Held();

        foreach (KeyCode kc in allKeyCodes)
        {
            if (unbindableKeys.Contains(kc) || !Input.GetKeyDown(kc)) continue;

            if (Modifiers.IsModifierKey(kc))
            {
                pendingModifierKey = kc;
                continue;
            }

            if (kc == KeyCode.Escape)
            {
                DebugMod.LogWarn($"The binding {bindName} has been unbound.");
                FinishRebind(bindName, null);
                return;
            }

            Binding candidate = new(held, kc);

            if (ConfirmCandidate(bindName, candidate))
            {
                keyWarning = null;
                FinishRebind(bindName, candidate);
            }
            else
            {
                pendingModifierKey = KeyCode.None;
            }

            return;
        }

        // Modifier pressed and released on its own
        if (pendingModifierKey != KeyCode.None && Input.GetKeyUp(pendingModifierKey))
        {
            Binding candidate = new Binding(pendingModifierKey);

            if (ConfirmCandidate(bindName, candidate))
            {
                keyWarning = null;
                FinishRebind(bindName, candidate);
            }
        }
    }

    private static bool ConfirmCandidate(string bindName, Binding candidate)
    {
        if (keyWarning == candidate) return true;

        foreach (string method in DebugMod.bindActions.Keys)
        {
            if (method != bindName && DebugMod.settings.binds.TryGetValue(method, out Binding key) && key == candidate)
            {
                DebugMod.LogConsole($"{candidate} already bound to {Localization.Get(method)}, press again to confirm");
                keyWarning = candidate;
                return false;
            }
        }

        return true;
    }

    private static void FinishRebind(string bindName, Binding? binding)
    {
        RebindTarget = null;
        DebugMod.UpdateBind(bindName, binding);
    }
}