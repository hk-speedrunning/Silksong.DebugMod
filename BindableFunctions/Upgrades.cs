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
            PlayerData.instance.nailUpgrades = 0;
            DebugMod.extraNailDamage = 0;
            DebugMod.LogConsole("Resetting needle damage to 5");
        }
        else if (PlayerData.instance.nailUpgrades == 4 || DebugMod.extraNailDamage < 0)
        {
            DebugMod.extraNailDamage += 4;
            DebugMod.LogConsole("Adding 4 extra needle damage");
        }
        else
        {
            PlayerData.instance.nailUpgrades++;
            DebugMod.LogConsole("Adding needle upgrade");
        }

        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
    }

    [BindableMethod(name = "UPGRADES_DECREASENEEDLEDAMAGE", category = "CATEGORY_UPGRADES")]
    public static void DecreaseNeedleDamage()
    {
        if (PlayerData.instance.nailUpgrades == 0 || DebugMod.extraNailDamage > 0)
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
            PlayerData.instance.nailUpgrades--;
            DebugMod.LogConsole("Removing needle upgrade");
        }

        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
    }

    [BindableMethod(name = "UPGRADES_INCREMENTCRAFTINGKIT", category = "CATEGORY_UPGRADES")]
    public static void IncrementKits()
    {
        if (PlayerData.instance.ToolKitUpgrades < 4)
        {
            PlayerData.instance.ToolKitUpgrades++;
            DebugMod.LogConsole($"Increasing crafting kit level (now {PlayerData.instance.ToolKitUpgrades})");
        }
        else
        {
            DebugMod.LogConsole("Crafting kit already at max level");
        }
    }

    [BindableMethod(name = "UPGRADES_DECREMENTCRAFTINGKIT", category = "CATEGORY_UPGRADES")]
    public static void DecrementKits()
    {
        if (PlayerData.instance.ToolKitUpgrades > 0)
        {
            PlayerData.instance.ToolKitUpgrades--;
            DebugMod.LogConsole($"Decreasing crafting kit level (now {PlayerData.instance.ToolKitUpgrades})");
        }
        else
        {
            DebugMod.LogConsole("Crafting kit already at base level");
        }
    }

    [BindableMethod(name = "UPGRADES_INCREMENTTOOLPOUCH", category = "CATEGORY_UPGRADES")]
    public static void IncrementPouches()
    {
        if (PlayerData.instance.ToolPouchUpgrades < 4)
        {
            PlayerData.instance.ToolPouchUpgrades++;
            DebugMod.LogConsole($"Increasing tool pouch level (now {PlayerData.instance.ToolPouchUpgrades})");
        }
        else
        {
            DebugMod.LogConsole("Tool pouch already at max level");
        }
    }

    [BindableMethod(name = "UPGRADES_DECREMENTTOOLPOUCH", category = "CATEGORY_UPGRADES")]
    public static void DecrementPouches()
    {
        if (PlayerData.instance.ToolPouchUpgrades > 0)
        {
            PlayerData.instance.ToolPouchUpgrades--;
            DebugMod.LogConsole($"Decreasing tool pouch level (now {PlayerData.instance.ToolPouchUpgrades})");
        }
        else
        {
            DebugMod.LogConsole("Tool pouch already at base level");
        }
    }

    [BindableMethod(name = "UPGRADES_INCREMENTSILKHEARTS", category = "CATEGORY_UPGRADES")]
    public static void IncrementSilkHeart()
    {
        PlayerData.instance.silkRegenMax++;
        DebugMod.LogConsole($"Incremented silk hearts (now {PlayerData.instance.silkRegenMax})");
    }

    [BindableMethod(name = "UPGRADES_DECREMENTSILKHEARTS", category = "CATEGORY_UPGRADES")]
    public static void DecrementSilkHeart()
    {
        if (PlayerData.instance.silkRegenMax > 0)
        {
            PlayerData.instance.silkRegenMax--;
            DebugMod.LogConsole($"Decremented silk hearts (now {PlayerData.instance.silkRegenMax})");
        }
        else
        {
            DebugMod.LogConsole("Already at 0 silk hearts");
        }
    }

    [BindableMethod(name = "WORLD_ALLMAPS", category = "CATEGORY_UPGRADES")]
    public static void UnlockAllMaps()
    {
        if (PlayerData.instance.DebugModAllMaps)
        {
            PlayerData.instance.DebugModAllMaps = false;

            PlayerData.instance.hasQuill = false;
            CollectableItemManager.IncrementVersion();

            DebugMod.LogConsole("Removed all maps");
            return;
        }

        PlayerData.instance.DebugModAllMaps = true;

        PlayerData.instance.hasQuill = true;
        PlayerData.instance.QuillState = 1;
        CollectableItemManager.IncrementVersion();

        foreach (GameMap.ZoneInfo zone in GameManager.instance.gameMap.mapZoneInfo)
        {
            foreach (GameMap.ParentInfo parent in zone.Parents)
            {
                foreach (GameMap.ZoneInfo.MapCache cache in parent.Maps)
                {
                    string sceneName = cache.SafeSceneName;
                    if (!string.IsNullOrEmpty(sceneName))
                    {
                        PlayerData.instance.scenesVisited.Add(sceneName);
                        PlayerData.instance.scenesMapped.Add(sceneName);
                    }
                }
            }
        }

        GameManager.instance.gameMap.SetupMap();

        DebugMod.LogConsole("Unlocked all maps");
    }

    [BindableMethod(name = "WORLD_ALLFASTTRAVEL", category = "CATEGORY_UPGRADES")]
    public static void UnlockAllFastTravel()
    {
        if (PlayerData.instance.DebugModAllFastTravel)
        {
            PlayerData.instance.DebugModAllFastTravel = false;
            DebugMod.LogConsole("Removed all fast travel");
            return;
        }

        PlayerData.instance.DebugModAllFastTravel = true;
        DebugMod.LogConsole("Unlocked all fast travel");
    }

    [BindableMethod(name = "WORLD_ALLBELLWAYS", category = "CATEGORY_UPGRADES")]
    public static void UnlockAllBellways()
    {
        if (PlayerData.instance.DebugModAllBellways)
        {
            PlayerData.instance.DebugModAllBellways = false;
            DebugMod.LogConsole("Removed all bellways");
            return;
        }

        PlayerData.instance.DebugModAllBellways = true;
        DebugMod.LogConsole("Unlocked all bellways");
    }

    [BindableMethod(name = "WORLD_ALLVENTRICAS", category = "CATEGORY_UPGRADES")]
    public static void UnlockAllVentricas()
    {
        if (PlayerData.instance.DebugModAllVentricas)
        {
            PlayerData.instance.DebugModAllVentricas = false;
            DebugMod.LogConsole("Removed all ventricas");
            return;
        }

        PlayerData.instance.DebugModAllVentricas = true;
        DebugMod.LogConsole("Unlocked all ventricas");
    }
    
    [BindableMethod(name = "WORLD_ALLISLANDS", category = "CATEGORY_UPGRADES", requiresGameVersion = 1)]
    public static void UnlockAllIslands()
    {
        if (PlayerData.instance.DebugModAllIslands)
        {
            PlayerData.instance.DebugModAllIslands = false;
            DebugMod.LogConsole("Removed all sea locations");
            return;
        }

        PlayerData.instance.DebugModAllIslands = true;
        DebugMod.LogConsole("Discovered all sea locations");
    }
}