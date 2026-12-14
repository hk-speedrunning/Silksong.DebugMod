using DebugMod.Helpers;
using DebugMod.Keybinds;
using System;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "MASKSANDVESSELS_GIVEMASK", category = "CATEGORY_MASKSANDVESSELS")]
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

    [BindableMethod(name = "MASKSANDVESSELS_GIVEVESSEL", category = "CATEGORY_MASKSANDVESSELS")]
    public static void GiveVessel()
    {
        if (PlayerData.instance.MPReserveMax < 99)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.MPReserveMax), PlayerData.instance.MPReserveMax + 33);
            HudHelper.RefreshVessels();

            DebugMod.LogConsole("Added soul vessel");
        }
        else
        {
            DebugMod.LogConsole("You have the maximum number of soul vessels");
        }
    }

    [BindableMethod(name = "MASKSANDVESSELS_TAKEMASK", category = "CATEGORY_MASKSANDVESSELS")]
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

    [BindableMethod(name = "MASKSANDVESSELS_TAKEVESSEL", category = "CATEGORY_MASKSANDVESSELS")]
    public static void TakeAwayVessel()
    {
        if (PlayerData.instance.MPReserveMax > 0)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.MPReserveMax), PlayerData.instance.MPReserveMax - 33);
            PlayerData.instance.MPReserve = Math.Min(PlayerData.instance.MPReserve, PlayerData.instance.MPReserveMax);
            HudHelper.RefreshVessels();

            DebugMod.LogConsole("Removed soul vessel");
        }
        else
        {
            DebugMod.LogConsole("You have the minimum number of soul vessels");
        }
    }

    [BindableMethod(name = "MASKSANDVESSELS_GIVEMASKSHARD", category = "CATEGORY_MASKSANDVESSELS")]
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

    [BindableMethod(name = "MASKSANDVESSELS_TAKEMASKSHARD", category = "CATEGORY_MASKSANDVESSELS")]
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

    [BindableMethod(name = "MASKSANDVESSELS_GIVEVESSELFRAGMENT", category = "CATEGORY_MASKSANDVESSELS")]
    public static void GiveVesselFragment()
    {
        if (PlayerData.instance.vesselFragments < 2)
        {
            PlayerData.instance.IncrementInt(nameof(PlayerData.vesselFragments));
            DebugMod.LogConsole("Added vessel fragment");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.vesselFragments), 0);
            GiveVessel();
        }
    }

    [BindableMethod(name = "MASKSANDVESSELS_TAKEVESSELFRAGMENT", category = "CATEGORY_MASKSANDVESSELS")]
    public static void TakeVesselFragment()
    {
        if (PlayerData.instance.vesselFragments > 0)
        {
            PlayerData.instance.DecrementInt(nameof(PlayerData.vesselFragments));
            DebugMod.LogConsole("Removed vessel fragment");
        }
        else
        {
            PlayerData.instance.SetInt(nameof(PlayerData.vesselFragments), 2);
            TakeAwayVessel();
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

    [BindableMethod(name = "MASKSANDVESSELS_ADDHEALTH", category = "CATEGORY_MASKSANDVESSELS")]
    public static void AddHealth()
    {
        if (CanModifyHealth(PlayerData.instance.health + 1))
        {
            HeroController.instance.AddHealth(1);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Added health");
        }
    }

    [BindableMethod(name = "MASKSANDVESSELS_TAKEHEALTH", category = "CATEGORY_MASKSANDVESSELS")]
    public static void TakeHealth()
    {
        if (CanModifyHealth(PlayerData.instance.health - 1))
        {
            HeroController.instance.TakeHealth(1);
            HudHelper.RefreshMasks();

            DebugMod.LogConsole("Took health");
        }
    }

    [BindableMethod(name = "MASKSANDVESSELS_ADDSOUL", category = "CATEGORY_MASKSANDVESSELS")]
    public static void AddSoul()
    {
        HeroController.instance.AddMPCharge(33);

        DebugMod.LogConsole("Added soul");
    }

    [BindableMethod(name = "MASKSANDVESSELS_TAKESOUL", category = "CATEGORY_MASKSANDVESSELS")]
    public static void TakeSoul()
    {
        HeroController.instance.TakeMP(33);

        DebugMod.LogConsole("Attempting to take soul");
    }

    [BindableMethod(name = "MASKSANDVESSELS_ADDLIFEBLOOD", category = "CATEGORY_MASKSANDVESSELS")]
    public static void Lifeblood()
    {
        EventRegister.SendEvent("ADD BLUE HEALTH");

        DebugMod.LogConsole("Attempting to add lifeblood");
    }
}