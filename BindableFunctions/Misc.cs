using System.Linq;
using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.UI;
using GlobalEnums;
using UnityEngine;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "MISC_SETHAZARDRESPAWN", category = "CATEGORY_MISC")]
    public static void SetHazardRespawn()
    {
        Vector3 manualRespawn = DebugMod.RefKnight.transform.position;
        HeroController.instance.SetHazardRespawn(manualRespawn, false);
        DebugMod.LogConsole("Manual respawn point on this map set to" + manualRespawn);
    }

    [BindableMethod(name = "MISC_HAZARDRESPAWN", category = "CATEGORY_MISC")]
    public static void Respawn()
    {
        if (GameManager.instance.IsGameplayScene() && !HeroController.instance.cState.dead &&
            PlayerData.instance.health > 0)
        {
            if (UIManager.instance.uiState.ToString() == "PAUSED")
            {
                InputHandler.Instance.StartCoroutine(GameManager.instance.PauseGameToggle());
                GameManager.instance.HazardRespawn();
                DebugMod.LogConsole("Closing pause menu and respawning...");
                return;
            }

            if (UIManager.instance.uiState.ToString() == "PLAYING")
            {
                HeroController.instance.RelinquishControl();
                GameManager.instance.HazardRespawn();
                HeroController.instance.RegainControl();
                DebugMod.LogConsole("Respawn signal sent");
                return;
            }

            DebugMod.LogConsole("How are you seeing this??? (please create a bug report)");
        }
    }

    [BindableMethod(name = "MISC_DAMAGESELF", category = "CATEGORY_MISC")]
    public static void SelfDamage()
    {
        if (PlayerData.instance.health <= 0)
        {
            DebugMod.LogConsole("Cannot damage self: health <= 0");
        }
        else if (HeroController.instance.cState.dead)
        {
            DebugMod.LogConsole("Cannot damage self: player is dead");
        }
        else if (!GameManager.instance.IsGameplayScene())
        {
            DebugMod.LogConsole("Cannot damage self: not a gameplay scene");
        }
        else if (HeroController.instance.cState.recoiling)
        {
            DebugMod.LogConsole("Cannot damage self: player is recoiling");
        }
        else if (HeroController.instance.cState.invulnerable)
        {
            DebugMod.LogConsole("Cannot damage self: player is invulnerable");
        }
        else
        {
            HeroController.instance.TakeDamage(HeroController.instance.gameObject, HeroController.instance.cState.facingRight ? CollisionSide.right : CollisionSide.left, 1, 1);
            DebugMod.LogConsole("Attempting self damage");
        }
    }

    [BindableMethod(name = "MISC_KILLSELF", category = "CATEGORY_MISC")]
    public static void KillSelf()
    {
        if (!HeroController.instance.cState.dead && !HeroController.instance.cState.transitioning)
        {
            HeroController.instance.StartCoroutine(HeroController.instance.Die());
            DebugMod.LogConsole("Killed player");
        }
    }

    [BindableMethod(name = "MISC_BREAKCOCOON", category = "CATEGORY_MISC")]
    public static void BreakCocoon()
    {
        int geo = PlayerData.instance.geoPool;
        PlayerData.instance.geoPool = 0;
        PlayerData.instance.shadeScene = "None";
        GameManager.instance.EndSoulLimiter();
        HeroController.instance.AddGeo(geo);
        FSMUtility.SendEventToGameObject(GameCameras.instance.soulOrbFSM.gameObject, "SOUL LIMITER DOWN", true);

        GameObject shade = GameManager.instance.sm.gameObject.scene.GetRootGameObjects()
            .FirstOrDefault(go => go.name == "Hollow Shade(Clone)");
        if (shade)
        {
            shade.LocateMyFSM("Shade Control").SendEvent("ZERO HP");
        }
    }

    [BindableMethod(name = "MISC_RESETCURRENTSCENEDATA", category = "CATEGORY_MISC")]
    public static void ResetCurrentScene()
    {
        DebugMod.saveLevelStateAction = GameManager.instance.GetSceneNameString();
        DebugMod.LogConsole("Clearing scene data from this scene, reload the scene to apply changes");
    }

    [BindableMethod(name = "MISC_BLOCKSCENEDATACHANGES", category = "CATEGORY_MISC")]
    public static void BlockCurrentSceneChanges()
    {
        DebugMod.saveLevelStateAction = "block";
        DebugMod.LogConsole("Scene data changes made since entering this scene will not be saved");
    }

    [BindableMethod(name = "MISC_LOCKKEYBINDS", category = "CATEGORY_MISC")]
    public static void ToggleLockKeyBinds()
    {
        DebugMod.KeyBindLock = !DebugMod.KeyBindLock;
        DebugMod.LogConsole($"{(DebugMod.KeyBindLock ? "Removing" : "Adding")} the ability to use keybinds");
    }

    [BindableMethod(name = "MISC_RESETCHEATS", category = "CATEGORY_MISC")]
    public static void Reset()
    {
        var pd = PlayerData.instance;
        var HC = HeroController.instance;
        var GC = GameCameras.instance;

        //nail damage
        DebugMod.extraNailDamage = 0;
        PlayerData.instance.SetInt(nameof(PlayerData.nailSmithUpgrades), 0);
        PlayerData.instance.SetInt(nameof(PlayerData.nailDamage), 5);
        PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");

        //Hero Light
        GameObject gameObject = DebugMod.RefKnight.transform.Find("HeroLight").gameObject;
        Color color = gameObject.GetComponent<SpriteRenderer>().color;
        color.a = 0.7f;
        gameObject.GetComponent<SpriteRenderer>().color = color;

        //Hide Hero
        tk2dSprite component = DebugMod.RefKnight.GetComponent<tk2dSprite>();
        color = component.color; color.a = 1f;
        component.color = color;

        // noclip
        DebugMod.noclip = false;
        DebugMod.RefKnight.GetComponent<Rigidbody2D>().constraints &= ~RigidbodyConstraints2D.FreezePosition;

        //rest all is self explanatory
        TimeScale.Reset();
        GC.tk2dCam.ZoomFactor = 1f;
        VisualMaskHelper.vignetteDisabled = false;
        DebugMod.HC.vignette.enabled = true;
        EnemiesPanel.hpBars = false;
        pd.infiniteAirJump = false;
        DebugMod.infiniteSoul = false;
        DebugMod.infiniteHP = false;
        pd.isInvincible = false;

        DebugMod.LogConsole("Reset all gameplay toggles");
    }
}