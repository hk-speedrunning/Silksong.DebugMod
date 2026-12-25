using DebugMod.BossFights;
using HarmonyLib;
using System.Collections;
using UnityEngine;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SetLoadedGameData), typeof(SaveGameData), typeof(int))]
    [HarmonyPostfix]
    private static void GameManager_SetLoadedGameData(SaveGameData saveGameData)
    {
        DebugMod.LoadCharacter();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadFirstScene))]
    [HarmonyPostfix]
    private static IEnumerator GameManager_LoadFirstScene(IEnumerator orig)
    {
        yield return orig;
        DebugMod.LoadCharacter();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.OnWillActivateFirstLevel))]
    [HarmonyPostfix]
    private static void GameManager_OnWillActivateFirstLevel()
    {
        DebugMod.LoadCharacter();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDead))]
    [HarmonyPrefix]
    private static void GameManager_PlayerDead()
    {
        DebugMod.LogConsole("Hero death detected");
        DebugMod.LogConsole($"\tGame playtime: {PlayerData.instance.playTime}");
        DebugMod.LogConsole($"\tRespawn scene: {PlayerData.instance.respawnScene}");
        DebugMod.LogConsole($"\tCocoon scene: {PlayerData.instance.HeroCorpseScene}");
        DebugMod.LogConsole($"\tCocoon rosaries: {PlayerData.instance.HeroCorpseMoneyPool}");
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.BeginSceneTransition))]
    [HarmonyPrefix]
    private static bool GameManager_BeginSceneTransition(GameManager.SceneLoadInfo info)
    {
        if (BossFightManager.PreventEnding(info.SceneName)) return false;

        BossFightManager.OnSceneTransition();
        DebugMod.OnLevelUnload();
        return true;
    }

    // Depending on the boss, endings start with either this or BeginSceneTransition
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.ChangeToScene))]
    [HarmonyPrefix]
    private static bool GameManager_ChangeToScene(string targetScene)
    {
        return !BossFightManager.PreventEnding(targetScene);
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadScene))]
    [HarmonyPrefix]
    private static void GameManager_LoadScene(ref string destScene)
    {
        DebugMod.OnLevelUnload();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSceneAdditive))]
    [HarmonyPrefix]
    private static void GameManager_LoadSceneAdditive(ref string destScene)
    {
        DebugMod.OnLevelUnload();
    }

    // This is where the Hollow Knight modding API loads mods and where it would invoke this hook

    [HarmonyPatch(typeof(OnScreenDebugInfo), nameof(OnScreenDebugInfo.Awake))]
    [HarmonyPrefix]
    private static void OnScreenDebugInfo_Awake()
    {
        if (!DebugMod.modsFinishedLoading)
        {
            DebugMod.modsFinishedLoading = true;
            DebugMod.OnFinishedLoadingMods();
        }
    }

    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.TakeDamage))]
    [HarmonyPrefix]
    private static void TakeDamage(HealthManager __instance, HitInstance hitInstance)
    {
        HitInstance scaled = __instance.ApplyDamageScaling(hitInstance);
        DebugMod.lastHit = scaled;
        DebugMod.lastDamage = __instance.damageOverride ? 1 : Mathf.RoundToInt(scaled.DamageDealt * scaled.Multiplier);

        DebugMod.lastScaling = __instance.damageScaling;

        int scaleLevel = hitInstance.DamageScalingLevel - 1;
        if (hitInstance.IsUsingNeedleDamageMult)
        {
            scaleLevel = PlayerData.instance.nailUpgrades;
        }
        else if (hitInstance.RepresentingTool && hitInstance.RepresentingTool.Type != ToolItemType.Skill)
        {
            scaleLevel = PlayerData.instance.ToolKitUpgrades;
        }
        DebugMod.lastScaleLevel = scaleLevel;
    }
}