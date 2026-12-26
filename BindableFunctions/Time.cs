using DebugMod.Fights;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using System;
using System.Collections;
using UnityEngine;

namespace DebugMod;

public static partial class BindableFunctions
{
    internal static int frameCounter = 0;

    [BindableMethod(name = "TIME_INCREASETIMESCALE", category = "CATEGORY_TIME")]
    public static void TimescaleUp() => TimeScale.CustomTimeScale = Mathf.Round(TimeScale.CustomTimeScale * 10 + 1f) / 10f;

    [BindableMethod(name = "TIME_DECREASETIMESCALE", category = "CATEGORY_TIME")]
    public static void TimescaleDown() => TimeScale.CustomTimeScale = Mathf.Round(TimeScale.CustomTimeScale * 10 - 1f) / 10f;

    [BindableMethod(name = "TIME_RESETTIMESCALE", category = "CATEGORY_TIME")]
    public static void TimescaleReset() => TimeScale.CustomTimeScale = 1f;

    [BindableMethod(name = "TIME_FASTFORWARD", category = "CATEGORY_TIME")]
    public static void FastForward(KeybindEvent keybindEvent)
    {
        if (keybindEvent == KeybindEvent.Press)
        {
            TimeScale.FastForwardScale = DebugMod.settings.FastForwardMultiplier;
        }
        else if (keybindEvent == KeybindEvent.Release)
        {
            TimeScale.FastForwardScale = 1f;
        }
    }

    [BindableMethod(name = "TIME_FREEZEGAME", category = "CATEGORY_TIME")]
    public static void PauseGameNoUI()
    {
        TimeScale.Frozen = !TimeScale.Frozen; // <- this will set timescale accordingly
        // We need to log here since TimeScale.Frozen is used on Advance Frame
        if (TimeScale.Frozen)
        {
            frameCounter = 0;
            DebugMod.LogConsole("Game frozen");
        }
        else
        {
            DebugMod.LogConsole("Game unfrozen");
        }
    }

    [BindableMethod(name = "TIME_FORCEPAUSE", category = "CATEGORY_TIME")]
    public static void ForcePause()
    {
        try
        {
            if (PlayerData.instance.disablePause || GameManager.instance.TimeSlowed ||
                UIManager.instance.ignoreUnpause && DebugMod.GetSceneName() != "Menu_Title" &&
                DebugMod.GM.IsGameplayScene())
            {
                GameManager.instance.timeSlowedCount = 0;
                UIManager.instance.ignoreUnpause = false;
                PlayerData.instance.disablePause = false;
                UIManager.instance.TogglePauseGame();
                DebugMod.LogConsole("Forcing pause menu because pause is disabled");
            }
            else
            {
                DebugMod.LogConsole("Pausing game");
                UIManager.instance.TogglePauseGame();
            }

            DebugMod.forcePaused = !GameManager.instance.isPaused;
        }
        catch (Exception e)
        {
            DebugMod.LogConsole("Error while attempting to pause, please create a bug report");
            DebugMod.Log("Error while attempting force pause:\n" + e);
        }
    }

    [BindableMethod(name = "TIME_ADVANCEFRAME", category = "CATEGORY_TIME")]
    public static void AdvanceFrame()
    {
        // The menu keeps the game frozen, so the frame would only end during the next fight, and freeze that
        if (FightMenu.IsOpen) return;

        if (TimeScale.Frozen == false) TimeScale.Frozen = true;
        frameCounter++;
        GameManager.instance.StartCoroutine(AdvanceMyFrame());
    }

    private static IEnumerator AdvanceMyFrame()
    {
        TimeScale.Frozen = false;
        yield return new WaitForFixedUpdate();
        TimeScale.Frozen = true;
    }

    [BindableMethod(name = "TIME_RESETFRAMECOUNTER", category = "CATEGORY_TIME")]
    public static void ResetFrameCounter()
    {
        DebugMod.LogConsole($"Frame counter reset (was {frameCounter})");
        frameCounter = 0;
    }
}