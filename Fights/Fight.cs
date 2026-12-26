using System;
using System.Collections;
using UnityEngine;

namespace DebugMod.Fights;

/// <summary>
/// Everything needed to put the player in front of a boss or into an arena, applied on top of the state from before the first fight
/// </summary>
public abstract class Fight
{
    /// <summary>Different for every fight, including those of another type</summary>
    public string Name;
    public string Scene;
    /// <summary>Additively loaded scenes that hold (parts of) the fight, only used to clear their scene data</summary>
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
    public FightQuest[] Quests = [];
    /// <summary>Changes to PlayerData that are not bools. Receives a copy, not the current PlayerData</summary>
    public Action<PlayerData> Prepare;
    /// <summary>Runs once the arena has finished loading, including on restarts, but not for savestates made during the fight</summary>
    public Func<IEnumerator> AfterLoad;
    /// <summary>
    /// How the fight is recognised as won, to restart it afterwards. Null if winning it starts an ending,
    /// which <see cref="FightManager.PreventEnding"/> handles
    /// </summary>
    public FightVictory Victory;
    public bool RequiresSeaOfSorrow;
}
