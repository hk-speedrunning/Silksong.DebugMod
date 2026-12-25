using DebugMod.SaveStates;
using System.Collections.Generic;
using System.Reflection;

namespace DebugMod.BossFights;

/// <summary>
/// A started boss fight, together with everything needed to restart it and to return from it
/// </summary>
internal sealed class BossFightSession
{
    public BossFight Fight;
    public SaveState FightState;

    /// <summary>The state from before the first fight, which all later fights are generated from as well</summary>
    public SaveState ReturnState;
    /// <summary>What is missing from that state. Kept as JSON, so that every load gets its own copy</summary>
    public Dictionary<FieldInfo, string> ReturnValues;
    /// <summary>Shared by all fights with the same state to return to</summary>
    public string ReturnId;
}