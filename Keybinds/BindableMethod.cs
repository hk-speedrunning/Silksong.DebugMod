using System;

namespace DebugMod.Keybinds;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public class BindableMethod : Attribute
{
    public string name;
    public string category;
    public bool allowLock = true;
    public int requiresGameVersion = 0;
}