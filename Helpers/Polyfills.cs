using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DebugMod.Helpers;

internal static class Polyfills
{
    // Rewritten ToolItemManager.AutoEquip() for game versions where it doesn't exist
    internal static void AutoEquipCrest(ToolCrest crest, bool removeTools)
    {
        if (!crest) crest = ToolItemManager.GetCrestByName(PlayerData.instance.PreviousCrestID);
        if (!crest.IsVisible) crest = null;
        if (!crest) crest = ToolItemManager.GetAllCrests().FirstOrDefault(c => c.IsVisible);
        if (!crest) return;

        if (crest.name != PlayerData.instance.CurrentCrestID)
        {
            PlayerData.instance.PreviousCrestID = PlayerData.instance.CurrentCrestID;
        }

        ToolItemManager.SetEquippedCrest(crest.name);
        PlayerData.instance.IsCurrentCrestTemp = false;

        if (removeTools)
        {
            List<string> equips = [];
            for (int i = 0; i < crest.Slots.Length; i++)
            {
                equips.Add("");
            }

            ToolItemManager.SetEquippedTools(crest.name, equips);
        }

        ToolItemManager.SendEquippedChangedEvent();
    }

    private static readonly MethodInfo hcDieMethod = typeof(HeroController).GetMethod(nameof(HeroController.Die), BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly bool hcDieTakesBool = hcDieMethod.GetParameters()[1].ParameterType == typeof(bool);

    internal static void HeroController_Die()
    {
        IEnumerator coro = (IEnumerator)hcDieMethod.Invoke(HeroController.instance, [false, hcDieTakesBool ? false : 0]);
        HeroController.instance.StartCoroutine(coro);
    }

    private static readonly MethodInfo exitedWaterMethod = typeof(HeroWaterController).GetMethod(nameof(HeroWaterController.ExitedWater), BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly bool exitedWaterHasExtraArg = exitedWaterMethod.GetParameters().Length > 1;

    internal static void HeroWaterController_ExitedWater(HeroWaterController instance)
    {
        exitedWaterMethod.Invoke(instance, exitedWaterHasExtraArg ? [true, false] : [true]);
    }
}