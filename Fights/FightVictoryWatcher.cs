using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DebugMod.Fights;

/// <summary>
/// Waits for the victory in a fight. Every signal except for events first has to be seen as not won,
/// since a fight that is already won when it starts would otherwise be restarted forever.
/// </summary>
internal static class FightVictoryWatcher
{
    // Looking through every object in the scene is slow
    private const float SEARCH_INTERVAL = 0.5f;

    // No fight can be won this quickly
    private const float MIN_FIGHT_DURATION = 1f;

    // Everything should have been loaded by then
    private const float MISSING_WARNING_DELAY = 10f;

    private static FightVictory victory;
    private static Coroutine watch;
    private static float nextSearch;
    private static float missingWarningTime;

    // The signal that was given, null until the fight is won. Only noted by events and dying enemies,
    // since those can be in the middle of game code that should not be interrupted
    private static string signal;

    private static FieldInfo flag;
    private static bool flagArmed;
    private static GameObject eventListener;

    // Everything with a matching path. The references are kept, since bosses can be moved to another parent
    private static readonly List<HealthManager> enemies = [];
    private static readonly List<BattleScene> battles = [];
    private static readonly List<PlayMakerFSM> fsms = [];
    private static readonly HashSet<Object> armed = [];

    /// <summary>
    /// Watches the loaded arena until the fight is won, then stops and calls <paramref name="onVictory"/> once.
    /// Replaces an earlier watch. Does nothing else if the fight has no <see cref="Fight.Victory"/>
    /// </summary>
    public static void Start(Fight fight, Action onVictory)
    {
        Stop();
        if (fight.Victory == null) return;

        victory = fight.Victory;
        missingWarningTime = Time.unscaledTime + MISSING_WARNING_DELAY;

        if (victory.Flag != null)
        {
            flag = typeof(PlayerData).GetField(victory.Flag);
            if (flag?.FieldType != typeof(bool))
            {
                DebugMod.LogError($"The victory in fight {fight.Name} uses an unknown PlayerData bool: {victory.Flag}");
                flag = null;
            }
        }

        if (victory.Event != null)
        {
            try
            {
                ListenForEvent();
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Can't listen for the event {victory.Event} in fight {fight.Name}: {e}");
            }
        }

        watch = DebugMod.instance.StartCoroutine(Watch(fight, onVictory));
    }

    /// <summary>Safe to call when nothing is watched</summary>
    public static void Stop()
    {
        if (watch != null) DebugMod.instance.StopCoroutine(watch);
        watch = null;

        // Also unregisters it from the event
        if (eventListener) Object.Destroy(eventListener);
        eventListener = null;

        // Works for destroyed enemies too
        foreach (HealthManager enemy in enemies)
        {
            enemy.OnDeath -= OnEnemyDeath;
        }

        enemies.Clear();
        battles.Clear();
        fsms.Clear();
        armed.Clear();
        victory = null;
        flag = null;
        flagArmed = false;
        signal = null;
        nextSearch = 0f;
    }

    // Not part of Start(), as a method that uses members which do not exist on an older patch can't be called at all
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ListenForEvent()
    {
        eventListener = new GameObject("FightVictoryListener");
        EventRegister.GetRegisterGuaranteed(eventListener, victory.Event).ReceivedEvent += OnEvent;
    }

    // Can still be called after stopping, since the listener is only destroyed at the end of the frame
    private static void OnEvent()
    {
        if (watch != null) signal ??= $"event {victory.Event}";
    }

    private static void OnEnemyDeath()
    {
        if (watch != null) signal ??= $"death of {victory.Enemy}";
    }

    private static IEnumerator Watch(Fight fight, Action onVictory)
    {
        float startTime = Time.time;

        while (signal == null)
        {
            yield return null;

            try
            {
                FindObjects();
                WarnIfMissing(fight);
                CheckFlag();
                CheckEnemies();
                CheckBattles();
                CheckFsms();
            }
            catch (Exception e)
            {
                DebugMod.LogError($"Can no longer tell when fight {fight.Name} is won: {e}");
                Stop();
                yield break;
            }
        }

        float duration = Time.time - startTime;
        DebugMod.LogDebug($"Fight {fight.Name} won after {duration:0.0} s, recognised by: {signal}");

        // Before the callback, as that can start the next watch
        Stop();

        if (duration < MIN_FIGHT_DURATION)
        {
            DebugMod.LogError($"Fight {fight.Name} was won as soon as it started, ignoring the victory");
            DebugMod.LogConsole("Fight won too quickly to restart it automatically, use Restart Fight");
            yield break;
        }

        onVictory();
    }

    // Bosses can be in a scene that is loaded later, so this is repeated until there is something to watch
    private static void FindObjects()
    {
        if (Time.unscaledTime < nextSearch) return;
        nextSearch = Time.unscaledTime + SEARCH_INTERVAL;

        if (victory.Enemy != null && enemies.All(enemy => !enemy))
        {
            string[] path = victory.Enemy.Split('/');
            enemies.AddRange(Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(enemy => MatchesPath(enemy.transform, path)));
        }

        if (victory.Battle != null && battles.All(battle => !battle))
        {
            string[] path = victory.Battle.Split('/');
            battles.AddRange(Object.FindObjectsByType<BattleScene>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(battle => MatchesPath(battle.transform, path)));
        }

        if (victory.FsmObject != null && fsms.All(fsm => !fsm))
        {
            string[] path = victory.FsmObject.Split('/');
            fsms.AddRange(Object.FindObjectsByType<PlayMakerFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(fsm => fsm.FsmName == victory.FsmName && MatchesPath(fsm.transform, path)));
        }
    }

    /// <summary>Logs once if the fight can't be recognised as won. Enemies that are still inactive are fine</summary>
    private static void WarnIfMissing(Fight fight)
    {
        if (Time.unscaledTime < missingWarningTime) return;

        string missing = null;
        if (victory.Enemy != null && enemies.Count == 0)
        {
            missing = $"enemy {victory.Enemy}";
        }
        else if (victory.Battle != null && battles.Count == 0)
        {
            missing = $"battle {victory.Battle}";
        }
        else if (victory.FsmObject != null && fsms.Count == 0)
        {
            missing = $"FSM {victory.FsmName} on {victory.FsmObject}";
        }
        // The variables of an FSM can be incomplete until it has been active
        else if (victory.FsmBool != null
            && fsms.Any(fsm => fsm && fsm.gameObject.activeInHierarchy && fsm.FsmVariables.FindFsmBool(victory.FsmBool) == null))
        {
            missing = $"bool {victory.FsmBool} in FSM {victory.FsmName} on {victory.FsmObject}";
        }
        if (missing == null) return;

        missingWarningTime = float.PositiveInfinity;
        DebugMod.LogWarn($"The victory in fight {fight.Name} may not be recognised, as this was not found: {missing}");
    }

    /// <summary>Whether the path of an object ends with the given names</summary>
    private static bool MatchesPath(Transform transform, string[] path)
    {
        for (int i = path.Length - 1; i >= 0; i--)
        {
            if (!transform || transform.name != path[i]) return false;
            transform = transform.parent;
        }

        return true;
    }

    private static void CheckFlag()
    {
        if (flag == null) return;

        // Loading a savestate replaces the instance
        bool value = (bool)flag.GetValue(PlayerData.instance);
        if (!value) flagArmed = true;
        else if (flagArmed) signal ??= $"flag {victory.Flag}";
    }

    private static void CheckEnemies()
    {
        foreach (HealthManager enemy in enemies)
        {
            // Not a victory, since enemies are also destroyed without having died
            if (!enemy) continue;

            if (armed.Contains(enemy))
            {
                // Some bosses only set this, while most are destroyed before it can be seen here
                if (enemy.isDead) signal ??= $"isDead of {victory.Enemy}";
            }
            else if (enemy.gameObject.activeInHierarchy && enemy.hp > 0 && !enemy.isDead)
            {
                enemy.OnDeath += OnEnemyDeath;
                armed.Add(enemy);
            }
        }
    }

    private static void CheckBattles()
    {
        foreach (BattleScene battle in battles)
        {
            if (!battle) continue;

            if (armed.Contains(battle))
            {
                // Set at the killing blow, while everything else about the end of a battle comes seconds later
                if (battle.completed) signal ??= $"end of {victory.Battle}";
            }
            else if (battle.gameObject.activeInHierarchy && !battle.completed)
            {
                armed.Add(battle);
            }
        }
    }

    private static void CheckFsms()
    {
        foreach (PlayMakerFSM fsm in fsms)
        {
            if (!fsm) continue;

            bool? finished = IsFinished(fsm);
            if (finished == false)
            {
                armed.Add(fsm);
            }
            else if (finished == true && armed.Contains(fsm))
            {
                signal ??= $"FSM {victory.FsmName} on {victory.FsmObject}, {victory.FsmBool ?? fsm.ActiveStateName}";
            }
        }
    }

    /// <summary>Null if the FSM is not ready yet</summary>
    private static bool? IsFinished(PlayMakerFSM fsm)
    {
        // Can be set by another FSM, so this one does not have to be running
        if (victory.FsmBool != null) return fsm.FsmVariables.FindFsmBool(victory.FsmBool)?.Value;

        string state = fsm.ActiveStateName;
        return string.IsNullOrEmpty(state) ? null : victory.FsmStates.Contains(state);
    }
}