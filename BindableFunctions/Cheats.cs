using DebugMod.Keybinds;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "CHEATS_KILLALL", category = "CATEGORY_CHEATS")]
    public static void KillAll()
    {
        int ctr = 0;

        foreach (HealthManager hm in Object.FindObjectsByType<HealthManager>(FindObjectsSortMode.None))
        {
            if (!hm.isDead)
            {
                hm.Die(null, AttackTypes.Generic, true);
                ctr++;
            }
        }
        DebugMod.LogConsole($"Killing {ctr} HealthManagers in scene");
    }

    [BindableMethod(name = "CHEATS_INFINITEJUMP", category = "CATEGORY_CHEATS")]
    public static void ToggleInfiniteJump()
    {
        PlayerData.instance.infiniteAirJump = !PlayerData.instance.infiniteAirJump;
        DebugMod.LogConsole("Infinite Jump set to " + PlayerData.instance.infiniteAirJump.ToString().ToUpper());
    }

    [BindableMethod(name = "CHEATS_INFINITESILK", category = "CATEGORY_CHEATS")]
    public static void ToggleInfiniteSilk()
    {
        DebugMod.infiniteSilk = !DebugMod.infiniteSilk;
        DebugMod.LogConsole("Infinite Silk set to " + DebugMod.infiniteSilk.ToString().ToUpper());
    }

    [BindableMethod(name = "CHEATS_INFINITEHP", category = "CATEGORY_CHEATS")]
    public static void ToggleInfiniteHP()
    {
        DebugMod.infiniteHP = !DebugMod.infiniteHP;
        DebugMod.LogConsole("Infinite HP set to " + DebugMod.infiniteHP.ToString().ToUpper());
    }

    [BindableMethod(name = "CHEATS_INFINITETOOLS", category = "CATEGORY_CHEATS")]
    public static void ToggleInfiniteTools()
    {
        DebugMod.infiniteTools = !DebugMod.infiniteTools;
        DebugMod.LogConsole("Infinite Tools set to " + DebugMod.infiniteTools.ToString().ToUpper());
    }

    [BindableMethod(name = "CHEATS_INVINCIBILITY", category = "CATEGORY_CHEATS")]
    public static void ToggleInvincibility()
    {
        DebugMod.playerInvincible = !DebugMod.playerInvincible;
        DebugMod.LogConsole("Invincibility set to " + DebugMod.playerInvincible.ToString().ToUpper());

        PlayerData.instance.isInvincible = DebugMod.Invincible;
    }

    [BindableMethod(name = "CHEATS_NOCLIP", category = "CATEGORY_CHEATS")]
    public static void ToggleNoclip()
    {
        DebugMod.noclip = !DebugMod.noclip;

        if (DebugMod.noclip)
        {
            DebugMod.LogConsole("Enabled noclip");
            DebugMod.noclipPos = DebugMod.RefKnight.transform.position;
        }
        else
        {
            DebugMod.LogConsole("Disabled noclip");
            DebugMod.RefKnight.GetComponent<Rigidbody2D>().constraints &= ~RigidbodyConstraints2D.FreezePosition;
        }

        PlayerData.instance.isInvincible = DebugMod.Invincible;
    }

    [BindableMethod(name = "CHEATS_NOCLIPSPEEDINCREASE", category = "CATEGORY_CHEATS")]
    public static void NoclipSpeedIncrease(KeybindEvent _) {}

    [BindableMethod(name = "CHEATS_TOGGLEHEROCOLLIDER", category = "CATEGORY_CHEATS")]
    public static void ToggleHeroCollider()
    {
        if (DebugMod.heroColliderDisabled)
        {
            DebugMod.heroColliderDisabled = false;
            DebugMod.RefHeroCollider.enabled = true;
            HeroBox.Inactive = false;
            DebugMod.LogConsole("Enabled hero collider" + (DebugMod.noclip ? " and disabled noclip" : ""));
            DebugMod.noclip = false;
            DebugMod.RefKnight.GetComponent<Rigidbody2D>().constraints &= ~RigidbodyConstraints2D.FreezePosition;
        }
        else
        {
            DebugMod.heroColliderDisabled = true;
            DebugMod.RefHeroCollider.enabled = false;
            HeroBox.Inactive = true;
            DebugMod.LogConsole("Disabled hero collider" + (DebugMod.noclip ? "" : " and enabled noclip"));
            DebugMod.noclip = true;
            DebugMod.noclipPos = DebugMod.RefKnight.transform.position;
        }
    }
}