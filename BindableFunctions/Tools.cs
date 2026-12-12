using DebugMod.Helpers;
using DebugMod.Keybinds;
using GlobalSettings;
using System.Collections.Generic;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "TOOLS_UNLOCKALLTOOLS", category = "CATEGORY_TOOLS")]
    public static void UnlockAllTools()
    {
        HashSet<string> upgrades =
        [
            "Curve Claws Upgraded",
            "WebShot Architect",
            "WebShot Weaver",
            "Mosscreep Tool 2",
            "Dazzle Bind Upgraded",
            "Shell Satchel"
        ];

        foreach (ToolItem tool in ToolItemManager.GetAllTools())
        {
            if (!upgrades.Contains(tool.name))
            {
                tool.Unlock(null, ToolItem.PopupFlags.None);
            }
            else
            {
                tool.Lock();
            }
        }

        DebugMod.LogConsole("Unlocked all tools");
    }

    [BindableMethod(name = "CRESTS_UNLOCKALLCRESTS", category = "CATEGORY_TOOLS")]
    public static void UnlockAllCrests()
    {
        ToolItemManager.UnlockAllCrests();

        // Would unlock all slots on crests, but this cannot be undone easily
        // and the same effect can be achieved by giving memory lockets instead.

        // if (ToolItemManager.Instance && ToolItemManager.Instance.crestList)
        // {
        //     foreach (ToolCrest crest in ToolItemManager.Instance.crestList)
        //     {
        //         crest.slots = crest.slots.Select(slotInfo => slotInfo with { IsLocked = false }).ToArray();
        //
        //         ToolCrestsData.Data crestData = crest.SaveData;
        //         if (crestData.Slots != null)
        //         {
        //             crestData.Slots = crestData.Slots.Select(slot => slot with { IsUnlocked = true }).ToList();
        //         }
        //         crest.SaveData = crestData;
        //     }
        // }

        DebugMod.LogConsole("Unlocked all crests");
    }

    [BindableMethod(name = "TOOLS_CRAFTTOOLS", category = "CATEGORY_TOOLS")]
    public static void CraftTools()
    {
        ToolItemManager.TryReplenishTools(true, ToolItemManager.ReplenishMethod.Bench);
        DebugMod.LogConsole("Crafted new tools");
    }

    [BindableMethod(name = "CRESTS_FREEEQUIP", category = "CATEGORY_TOOLS")]
    public static void FreeEquip()
    {
        if (DebugMod.freeEquip)
        {
            DebugMod.freeEquip = false;
            DebugMod.LogConsole("You can no longer change crests and tools away from a bench");
        }
        else
        {
            DebugMod.freeEquip = true;
            DebugMod.LogConsole("You can now change crests and tools away from a bench");
        }
    }

    [BindableMethod(name = "CRESTS_TOGGLECURSED", category = "CATEGORY_TOOLS")]
    public static void ToggleCursed()
    {
        if (Gameplay.CursedCrest.IsEquipped)
        {
            ToolItemManager.ResetPreviousCrest();
            PlayerData.instance.PreviousCrestID = "";
            Polyfills.AutoEquipCrest(null, false);
            DebugMod.LogConsole("Disabled cursed state");
        }
        else
        {
            Polyfills.AutoEquipCrest(Gameplay.CursedCrest, true);
            DebugMod.LogConsole("Enabled cursed state");
        }

        HeroController.instance.UpdateSilkCursed();
    }

    [BindableMethod(name = "CRESTS_TOGGLECLOAKLESS", category = "CATEGORY_TOOLS")]
    public static void ToggleCloakless()
    {
        if (Gameplay.CloaklessCrest.IsEquipped)
        {
            ToolItemManager.ResetPreviousCrest();
            PlayerData.instance.PreviousCrestID = "";
            Polyfills.AutoEquipCrest(null, false);
            DebugMod.LogConsole("Disabled cloakless state");
        }
        else
        {
            Polyfills.AutoEquipCrest(Gameplay.CloaklessCrest, true);
            DebugMod.LogConsole("Enabled cloakless state");
        }

        // In case the player was cursed before this
        if (PlayerData.instance.PreviousCrestID == "Cursed")
        {
            HeroController.instance.UpdateSilkCursed();
        }

        // Forces animations to update immediately instead of the next time the animation clip changes
        HeroController.instance.ResetAllCrestState();
        HeroController.instance.animCtrl.PlayFromFrame(HeroController.instance.animCtrl.animator.CurrentClip.name,
            HeroController.instance.animCtrl.animator.CurrentFrame, true);
    }
}