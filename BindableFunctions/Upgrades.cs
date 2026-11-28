using DebugMod.Helpers;
using DebugMod.Keybinds;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "UPGRADES_INCREASENEEDLEDAMAGE", category = "CATEGORY_UPGRADES")]
    public static void IncreaseNeedleDamage()
    {
        if (PlayerData.instance.nailDamage == 0)
        {
            PlayerData.instance.SetInt(nameof(PlayerData.nailSmithUpgrades), 0);
            PlayerData.instance.SetInt(nameof(PlayerData.nailDamage), 5);
            DebugMod.extraNailDamage = 0;
            DebugMod.LogConsole("Resetting needle damage to 5");
        }
        else if (PlayerData.instance.nailSmithUpgrades == 4 || DebugMod.extraNailDamage < 0)
        {
            DebugMod.extraNailDamage += 4;
            DebugMod.LogConsole("Adding 4 extra needle damage");
        }
        else
        {
            PlayerData.instance.IncrementInt(nameof(PlayerData.nailSmithUpgrades));
            PlayerData.instance.SetInt(nameof(PlayerData.nailDamage), PlayerData.instance.nailDamage + 4);
            DebugMod.LogConsole("Adding needle upgrade");
        }

        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
    }

    [BindableMethod(name = "UPGRADES_DECREASENEEDLEDAMAGE", category = "CATEGORY_UPGRADES")]
    public static void DecreaseNeedleDamage()
    {
        if (PlayerData.instance.nailSmithUpgrades == 0 || DebugMod.extraNailDamage > 0)
        {
            DebugMod.extraNailDamage -= 4;
            if (DebugMod.extraNailDamage < -5)
            {
                DebugMod.extraNailDamage = -5;
                DebugMod.LogConsole("Setting needle damage to 0");
            }
            else
            {
                DebugMod.LogConsole("Reducing needle damage by 4");
            }
        }
        else
        {
            PlayerData.instance.DecrementInt(nameof(PlayerData.nailSmithUpgrades));
            PlayerData.instance.SetInt(nameof(PlayerData.nailDamage), PlayerData.instance.nailDamage - 4);
            DebugMod.LogConsole("Removing needle upgrade");
        }

        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
    }
}