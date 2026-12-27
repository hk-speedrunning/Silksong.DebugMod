using DebugMod.Fights;
using HarmonyLib;
using HutongGames.PlayMaker;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DebugMod.Patches;

/// <summary>
/// Keeps kills out of the Hunter's Journal while there is a fight to return from. Returning would undo them,
/// but the game shows messages for them, and saves them when the player quits during a fight
/// </summary>
[HarmonyPatch]
internal static class JournalPatches
{
    // Far more than the enemies that can die at once
    private const int MAX_CALLS_PER_FRAME = 100;

    // The others repeat RecordKill() until an entry is complete. They would never end if only that was blocked
    private static readonly (string Type, string Name)[] methods =
    [
        (nameof(EnemyJournalManager), nameof(EnemyJournalManager.RecordKill)),
        (nameof(EnemyDeathEffects), nameof(EnemyDeathEffects.RecordKillForJournal)),
        (nameof(CompleteJournalRecord), nameof(CompleteJournalRecord.OnEnter)),
        (nameof(CompleteJournalRecordV2), nameof(CompleteJournalRecordV2.OnEnter))
    ];

    private static int lastFrame;
    private static int calls;

    // Looked up by name since they may be missing or have other parameters on some patches
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> FindMethods() => methods.SelectMany(method =>
    {
        Type type = typeof(EnemyJournalManager).Assembly.GetType(method.Type);
        return type == null ? [] : AccessTools.GetDeclaredMethods(type).Where(declared => declared.Name == method.Name);
    });

    [HarmonyPrefix]
    private static bool BlockDuringFight(MethodBase __originalMethod, object __instance)
    {
        if (FightManager.Current == null) return true;

        // In case another patch has more of these loops, as counting the kills is better than freezing the game
        if (__originalMethod.Name == nameof(EnemyJournalManager.RecordKill) && IsRepeating()) return true;

        // Its state would otherwise wait for it
        if (__instance is FsmStateAction action) action.Finish();

        return false;
    }

    private static bool IsRepeating()
    {
        if (Time.frameCount != lastFrame)
        {
            lastFrame = Time.frameCount;
            calls = 0;
        }

        return ++calls > MAX_CALLS_PER_FRAME;
    }
}
