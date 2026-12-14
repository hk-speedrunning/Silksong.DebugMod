using DebugMod.Keybinds;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "CONSUMABLES_GIVEGEO", category = "CATEGORY_CONSUMABLES")]
    public static void GiveGeo()
    {
        HeroController.instance.AddGeo(1000);
        DebugMod.LogConsole("Giving player 1000 geo");
    }

}