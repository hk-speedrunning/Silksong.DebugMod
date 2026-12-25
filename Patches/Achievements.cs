using DebugMod.BossFights;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DebugMod.Patches;

/// <summary>
/// Blocks achievements and menu styles while there is a boss fight to return from, since returning can't undo them
/// </summary>
[HarmonyPatch]
internal static class AchievementPatches
{
    // Everything that unlocks or queues them goes through one of these
    private static readonly (Type Type, string Name)[] methods =
    [
        (typeof(AchievementHandler), nameof(AchievementHandler.AwardAchievementToPlayer)),
        (typeof(AchievementHandler), nameof(AchievementHandler.UpdateAchievementProgress)),
        (typeof(AchievementHandler), nameof(AchievementHandler.QueueAchievement)),
        (typeof(AchievementHandler), nameof(AchievementHandler.QueueAchievementProgress)),
        (typeof(GameManager), nameof(GameManager.QueuedMenuStyleUnlock)),
        (typeof(MenuStyleUnlock), nameof(MenuStyleUnlock.Unlock))
    ];

    // Looked up by name since they may be missing or have other parameters on some patches, and one failure stops the rest
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> FindMethods() => methods.SelectMany(method =>
        AccessTools.GetDeclaredMethods(method.Type).Where(declared => declared.Name == method.Name));

    [HarmonyPrefix]
    private static bool BlockDuringBossFight(MethodBase __originalMethod, object[] __args)
    {
        if (BossFightManager.Current == null) return true;

        DebugMod.LogDebug($"Blocked during a boss fight: {__originalMethod.Name}({string.Join(", ", __args)})");
        return false;
    }
}