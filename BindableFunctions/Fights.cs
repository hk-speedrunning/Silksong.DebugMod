using DebugMod.Fights;
using DebugMod.Keybinds;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "FIGHTS_RESTART", category = "CATEGORY_FIGHTS")]
    public static void RestartFight()
    {
        FightManager.Restart();
    }

    [BindableMethod(name = "FIGHTS_RETURN", category = "CATEGORY_FIGHTS")]
    public static void ReturnFromFight()
    {
        FightManager.Return();
    }

    [BindableMethod(name = "FIGHTS_TOGGLEBOSSWAVES", category = "CATEGORY_FIGHTS")]
    public static void ToggleBossWaves()
    {
        DebugMod.settings.BossWaves = !DebugMod.settings.BossWaves;
        DebugMod.LogConsole($"Boss fights will {(DebugMod.settings.BossWaves ? "include" : "skip")} enemy waves from the next start or restart");
    }

    [BindableMethod(name = "FIGHTS_TOGGLEMENU", category = "CATEGORY_FIGHTS")]
    public static void ToggleFightMenu()
    {
        DebugMod.settings.MenuAfterFight = !DebugMod.settings.MenuAfterFight;
        DebugMod.LogConsole($"Fights will {(DebugMod.settings.MenuAfterFight ? "open a menu" : "restart by themselves")} after they are won or lost");
    }
}