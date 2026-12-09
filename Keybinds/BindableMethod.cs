using System;
using System.Reflection;

namespace DebugMod.Keybinds;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public class BindableMethod : Attribute
{
    public string name;
    public string category;
    public bool allowLock = true;
}