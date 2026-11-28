using DebugMod.Helpers;
using DebugMod.Keybinds;
using System;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "MASKSANDSPOOLS_GIVEMASK", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void GiveMask()
    {
        if (PlayerData.instance.maxHealthBase < 10)
        {
            HeroController.instance.MaxHealth();
            HeroController.instance.AddToMaxHealth(1);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Added mask");
        }
        else
        {
            DebugMod.LogConsole("You have the maximum number of masks");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_GIVESPOOL", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void GiveSpool()
    {
        if (PlayerData.instance.MPReserveMax < 99)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.MPReserveMax), PlayerData.instance.MPReserveMax + 33);
            HudHelper.RefreshSpool();

            DebugMod.LogConsole("Added spool");
        }
        else
        {
            DebugMod.LogConsole("You have the maximum number of spools");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKEMASK", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeAwayMask()
    {
        if (PlayerData.instance.maxHealthBase > 1)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.maxHealth), PlayerData.instance.maxHealth - 1);
            PlayerData.instance.SetInt(nameof(PlayerData.maxHealthBase), PlayerData.instance.maxHealthBase - 1);
            PlayerData.instance.health = Math.Min(PlayerData.instance.health, PlayerData.instance.maxHealth);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Removed mask");
        }
        else
        {
            DebugMod.LogConsole("You have the minimum number of masks");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKESPOOL", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeAwaySpool()
    {
        if (PlayerData.instance.MPReserveMax > 0)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.MPReserveMax), PlayerData.instance.MPReserveMax - 33);
            PlayerData.instance.MPReserve = Math.Min(PlayerData.instance.MPReserve, PlayerData.instance.MPReserveMax);
            HudHelper.RefreshSpool();

            DebugMod.LogConsole("Removed spool");
        }
        else
        {
            DebugMod.LogConsole("You have the minimum number of spools");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_GIVEMASKSHARD", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void GiveMaskShard()
    {
        if (PlayerData.instance.heartPieces < 3)
        {
            PlayerData.instance.IncrementInt(nameof(PlayerData.heartPieces));
            DebugMod.LogConsole($"Added mask shard (now {PlayerData.instance.heartPieces})");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.heartPieces), 0);
            GiveMask();
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKEMASKSHARD", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeMaskShard()
    {
        if (PlayerData.instance.heartPieces > 0)
        {
            PlayerData.instance.DecrementInt(nameof(PlayerData.heartPieces));
            DebugMod.LogConsole($"Removed mask shard (now {PlayerData.instance.heartPieces})");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.heartPieces), 3);
            TakeAwayMask();
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_GIVESPOOLFRAGMENT", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void GiveSpoolFragment()
    {
        if (PlayerData.instance.vesselFragments < 2)
        {
            PlayerData.instance.IncrementInt(nameof(PlayerData.vesselFragments));
            DebugMod.LogConsole("Added spool fragment");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.vesselFragments), 0);
            GiveSpool();
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKESPOOLFRAGMENT", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeSpoolFragment()
    {
        if (PlayerData.instance.vesselFragments > 0)
        {
            PlayerData.instance.DecrementInt(nameof(PlayerData.vesselFragments));
            DebugMod.LogConsole("Removed spool fragment");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.vesselFragments), 2);
            TakeAwaySpool();
        }
    }

    private static bool CanModifyHealth(int health)
    {
        if (health <= 0)
        {
            DebugMod.LogConsole("Cannot add/take health: health <= 0");
            return false;
        }

        if (HeroController.instance.cState.dead)
        {
            DebugMod.LogConsole("Cannot add/take health: player is dead");
            return false;
        }

        if (!GameManager.instance.IsGameplayScene())
        {
            DebugMod.LogConsole("Cannot add/take health: not a gameplay scene");
            return false;
        }

        return true;
    }

    [BindableMethod(name = "MASKSANDSPOOLS_ADDHEALTH", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void AddHealth()
    {
        if (CanModifyHealth(PlayerData.instance.health + 1))
        {
            HeroController.instance.AddHealth(1);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Added health");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKEHEALTH", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeHealth()
    {
        if (CanModifyHealth(PlayerData.instance.health - 1))
        {
            HeroController.instance.TakeHealth(1);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Took health");
        }
    }

    [BindableMethod(name = "MASKSANDSPOOLS_ADDSILK", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void AddSilk()
    {
        HeroController.instance.AddMPCharge(33);

        DebugMod.LogConsole("Added silk");
    }

    [BindableMethod(name = "MASKSANDSPOOLS_TAKESILK", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void TakeSilk()
    {
        HeroController.instance.TakeMP(33);

        DebugMod.LogConsole("Attempting to take silk");
    }

    [BindableMethod(name = "MASKSANDSPOOLS_ADDLIFEBLOOD", category = "CATEGORY_MASKSANDSPOOLS")]
    public static void Lifeblood()
    {
        EventRegister.SendEvent("ADD BLUE HEALTH");

        DebugMod.LogConsole("Attempting to add lifeblood");
    }
}