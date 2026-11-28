using Modding;
using System;

namespace DebugMod.Helpers;

internal static class InteropHelper
{
    internal static string I18NModId = "org.silksong-modding.i18n";

    internal static IMod GetPlugin(string id)
    {
        return ModHooks.GetMod(id);
    }

    internal static bool IsModInstalled(string id)
    {
        return ModHooks.GetMod(id) != null;
    }

    internal static bool IsModInstalled(string id, Version minVersion)
    {
        if (ModHooks.GetMod(id) is IMod mod)
        {
            return new Version(mod.GetVersion()) >= minVersion;
        }

        return false;
    }

    internal static bool IsModInstalled(string id, string minVersion)
    {
        return IsModInstalled(id, new Version(minVersion));
    }
}