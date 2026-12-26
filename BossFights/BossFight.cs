using System;
using System.Collections;
using UnityEngine;

namespace DebugMod.BossFights;

/// <summary>
/// Everything needed to put the player in front of a boss, applied on top of the state from before the first fight
/// </summary>
public sealed class BossFight
{
    public string Name;
    /// <summary>The name of the act 3 version, in which the boss is infused with void. Null if there is none</summary>
    public string VoidName;
    public string Scene;
    /// <summary>Additively loaded scenes that hold (parts of) the boss, only used to clear their scene data</summary>
    public string[] ExtraScenes = [];
    public Vector2 Position;
    public bool FacingRight = true;
    /// <summary>Always applied, so that the arena is the same regardless of the act the player is in</summary>
    public bool Act3;
    /// <summary>PlayerData bools, use nameof() as fields added in DLC do not exist on older patches</summary>
    public string[] SetTrue = [];
    public string[] SetFalse = [];
    /// <summary>
    /// Names of objects in the arena that are already broken or opened, as the player always does that on the way in.
    /// Some of them would otherwise hide the arena
    /// </summary>
    public string[] Opened = [];
    public BossFightQuest[] Quests = [];
    /// <summary>Changes to PlayerData that are not bools. Receives a copy, not the current PlayerData</summary>
    public Action<PlayerData> Prepare;
    /// <summary>Runs once the arena has finished loading, including on restarts, but not for savestates made during the fight</summary>
    public Func<IEnumerator> AfterLoad;
    /// <summary>
    /// Skips the waves of regular enemies before the boss, null if there are none.
    /// Runs after <see cref="AfterLoad"/>, unless the player has chosen to fight them
    /// </summary>
    public Func<IEnumerator> SkipWaves;
    /// <summary>
    /// How the fight is recognised as won, to restart it afterwards. Null if winning it starts an ending,
    /// which <see cref="BossFightManager.PreventEnding"/> handles
    /// </summary>
    public BossFightVictory Victory;
    public bool RequiresSeaOfSorrow;

    /// <summary>Creates the act 3 version of this fight. Nothing else is needed, as the game itself infuses these bosses with void</summary>
    public BossFight ToVoid()
    {
        BossFight fight = (BossFight)MemberwiseClone();
        fight.Name = VoidName;
        fight.VoidName = null;
        fight.Act3 = true;
        return fight;
    }
}

public enum BossFightQuestState
{
    NotAccepted,
    Accepted,
    Completed
}

public readonly struct BossFightQuest(string name, BossFightQuestState state)
{
    public readonly string Name = name;
    public readonly BossFightQuestState State = state;
}