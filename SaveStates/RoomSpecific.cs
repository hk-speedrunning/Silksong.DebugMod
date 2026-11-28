using System.Collections;

namespace DebugMod.SaveStates;

public static class RoomSpecific
{
    #region roomspecifics
    internal static string SaveRoomSpecific(string scene)
    {
        return "";
    }

    internal static IEnumerator DoRoomSpecific(string scene, string options)
    {
        if (options == scene)
        {
            // Legacy way of running generic fixes, no need to warn
            yield break;
        }

        DebugMod.LogConsole($"Invalid room-specific options for {scene}: {options}");
    }
    #endregion

    #region genericfixes
    // Fixes specific to a room that do not require additional options
    internal static IEnumerator DoGenericFixes(string scene)
    {
        yield break;
    }
    #endregion

    #region backwardscompat
    // Fill in missing roomspecifics / change format if needed and possible
    internal static void BackwardsCompat(string scene, ref string options)
    {
    }
    #endregion
}