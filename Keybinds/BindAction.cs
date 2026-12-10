using DebugMod.Helpers;
using System;
using System.Reflection;

namespace DebugMod.Keybinds;

public class BindAction
{
    public string Name { get; }
    public string Category { get; }
    public bool AllowLock { get; }
    // Most keybinds take no arguments, but keybinds designed for holding a key
    // need to receive additional information to work, in the form of a KeybindEvent
    public bool IsHeld { get; }

    private readonly Delegate action;

    public BindAction(string name, string category, bool allowLock, Action action)
    {
        Name = name;
        Category = category;
        AllowLock = allowLock;
        this.action = action;
    }

    public BindAction(string name, string category, bool allowLock, Action<KeybindEvent> action)
    {
        Name = name;
        Category = category;
        AllowLock = allowLock;
        this.action = action;
        IsHeld = true;
    }

    public BindAction(BindableMethod attribute, MethodInfo method)
    {
        Name = attribute.name;
        Category = attribute.category;
        AllowLock = attribute.allowLock;

        if (method.GetParameters().Length > 0)
        {
            action = (Action<KeybindEvent>)Delegate.CreateDelegate(typeof(Action<KeybindEvent>), method);
            IsHeld = true;
        }
        else
        {
            action = (Action)Delegate.CreateDelegate(typeof(Action), method);
        }
    }

    public void Invoke() => Invoke(KeybindEvent.Press);

    public void Invoke(KeybindEvent keybindEvent)
    {
        if (IsHeld)
        {
            ((Action<KeybindEvent>)action)(keybindEvent);
        }
        else if (keybindEvent == KeybindEvent.Press)
        {
            ((Action)action)();
        }
    }

    public string LocalizeName()
    {
        string localized = Localization.Get(Name);

        if (IsHeld)
        {
            localized = string.Format(Localization.Get("KEYBIND_HOLDFORMAT"), localized);
        }

        return localized;
    }
}