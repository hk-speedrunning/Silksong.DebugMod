using DebugMod.BossFights;
using DebugMod.Keybinds;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "BOSSES_RESTART", category = "CATEGORY_BOSSES")]
    public static void RestartBossFight()
    {
        BossFightManager.Restart();
    }

    [BindableMethod(name = "BOSSES_RETURN", category = "CATEGORY_BOSSES")]
    public static void ReturnFromBossFight()
    {
        BossFightManager.Return();
    }

    [BindableMethod(name = "BOSSES_TOGGLEWAVES", category = "CATEGORY_BOSSES")]
    public static void ToggleBossFightWaves()
    {
        DebugMod.settings.BossFightWaves = !DebugMod.settings.BossFightWaves;
        DebugMod.LogConsole($"Boss fights will {(DebugMod.settings.BossFightWaves ? "include" : "skip")} enemy waves from the next start or restart");
    }
}