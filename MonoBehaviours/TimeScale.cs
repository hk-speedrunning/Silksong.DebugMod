using HarmonyLib;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace DebugMod.MonoBehaviours;

[HarmonyPatch]
public static class TimeScale
{
    static TimeManager.TimeControlInstance tFreeze = new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
    static TimeManager.TimeControlInstance tScale = new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
    static TimeManager.TimeControlInstance tFastForward = new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
    static readonly object debugModFreezeOwner = new();
    static readonly HashSet<object> freezeOwners = [];
    static float TimeScaleMultiplier => tFreeze.TimeScale * tScale.TimeScale * tFastForward.TimeScale;

    /// <summary>Sets a custom time scale multiplier for the game. This is relative to the game's existing,
    /// time scale, which means it scales the time of all gameplay, rather than setting <c>Time.timeScale</c> directly.
    /// Note: use <c>TimeScale.Frozen</c> for freezing/unfreezing</summary>
    public static float CustomTimeScale
    {
        get => tScale.timeScale;
        set
        {
            float prevValue = CustomTimeScale;
            if (value == prevValue || value < 0f)
                return; // unchanged

            tScale.TimeScale = value;
            string adjustmentText = value > prevValue ? "increased" : "decreased";
            DebugMod.LogConsole($"Timescale {adjustmentText} to {CustomTimeScale:0.0}");
            CheckHookRequirement();
        }
    }

    /// <summary>Will freeze time in the game, independently of any other time scale settings</summary>
    public static bool Frozen
    {
        get => freezeOwners.Contains(debugModFreezeOwner);
        set => VoteFreeze(debugModFreezeOwner, value);
    }

    public static float FastForwardScale
    {
        get => tFastForward.timeScale;
        set
        {
            if (Mathf.Approximately(value, FastForwardScale) || value < 0f) return;
            tFastForward.TimeScale = value;
            CheckHookRequirement();
        }
    }

    static bool IsScalingTime => Mathf.Approximately(TimeScaleMultiplier, 1f) == false;
    static bool IsUsingSpedUpTime => TimeScaleMultiplier > 1f;

    public static void VoteFreeze(object owner, bool frozen)
    {
        bool wasFrozen = freezeOwners.Count > 0;
        if (frozen) freezeOwners.Add(owner);
        else freezeOwners.Remove(owner);

        bool isFrozen = freezeOwners.Count > 0;
        if (wasFrozen == isFrozen) return;

        tFreeze.TimeScale = isFrozen ? 0f : 1f;

        bool cameraExistsAndIsntPaused = GameManager.UnsafeInstance != null && GameCameras.instance != null && GameManager.instance.isPaused == false;
        if (isFrozen)
        {
            if (cameraExistsAndIsntPaused) GameCameras.instance.StopCameraShake();
        }
        else
        {
            if (cameraExistsAndIsntPaused) GameCameras.instance.ResumeCameraShake();
        }

        CheckHookRequirement();
    }

    /// <summary>Unfreezes and resets timescale to 1</summary>
    public static void Reset()
    {
        freezeOwners.Clear();
        tFreeze?.TimeScale = 1f;
        tScale?.TimeScale = 1f;
        tFastForward?.TimeScale = 1f;
    }

    internal static void Initialize()
    {
        tFreeze ??= new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
        tScale ??= new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
        tFastForward ??= new(1, TimeManager.TimeControlInstance.Type.Multiplicative);
    }

    internal static void Release()
    {
        tFreeze?.Release();
        tScale?.Release();
        tFastForward?.Release();

        UnhookFreezeCoroutines();
    }

    // We keep one additional scalar on TimeManager, which is well-designed & manages multiplicative scaling for us :)

    // On later patches (at least <=1.0.30000) TimeManager.UpdateTimeScale checks for IsCheatsEnabled;
    // we replace with our own method to shortcut this check when necessary.
    [HarmonyILManipulator]
    [HarmonyPatch(typeof(TimeManager), "UpdateTimeScale")]
    public static void UpdateTimeScaleILHook(ILContext il)
    {
        ILCursor cursor = new(il);
        if (!cursor.TryGotoNext(inst =>
                inst.OpCode == OpCodes.Call
                && ((MethodReference)inst.Operand).FullName.Contains("CheatManager::get_IsCheatsEnabled")
            ))
        {
            DebugMod.LogDebug("Cheats check not present; skipping UpdateTimeScale patch");
            return;
        }

        cursor.Remove();
        cursor.EmitDelegate(() => IsUsingSpedUpTime || CheatManager.IsCheatsEnabled);
    }

    // FreezeMoment and SetTimeScale (with duration) does not take time scale into account,
    // so this will force those method to scale unscaledDeltaTime
    // by custom time scale we're using
    private static bool hooksActive;
    private static ILHook[] _coroutineHooks;

    static void CheckHookRequirement()
    {
        if (!hooksActive && IsScalingTime)
            HookFreezeCoroutines();
        else if (hooksActive && !IsScalingTime)
            UnhookFreezeCoroutines();
    }

    static void HookFreezeCoroutines()
    {
        hooksActive = true;
        _coroutineHooks = new ILHook[FreezeCoroutines.Length];
        foreach ((MethodInfo coro, int idx) in FreezeCoroutines.Select((mi, idx) => (mi, idx)))
            _coroutineHooks[idx] = new ILHook(coro, ScaleFreeze);
    }

    static void UnhookFreezeCoroutines()
    {
        if (hooksActive == false)
            return;
        hooksActive = false;
        foreach (ILHook hook in _coroutineHooks)
            hook.Dispose();
    }

    private static readonly MethodInfo[] FreezeCoroutines = (
        from method in typeof(GameManager).GetMethods()
        where method.Name.StartsWith("FreezeMoment") || method.Name.StartsWith("SetTimeScale")
        where method.ReturnType == typeof(IEnumerator)
        select method.GetCustomAttribute<IteratorStateMachineAttribute>()
        into attr
        select attr.StateMachineType
        into type
        select type.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Instance)
    ).ToArray();


    private static void ScaleFreeze(ILContext il)
    {
        var cursor = new ILCursor(il);

        cursor.GotoNext
        (
            MoveType.After,
            x => x.MatchLdfld(out _),
            x => x.MatchCall<Time>("get_unscaledDeltaTime")
        );

        cursor.EmitDelegate<Func<float>>(() => TimeScaleMultiplier);

        cursor.Emit(OpCodes.Mul);
    }

}