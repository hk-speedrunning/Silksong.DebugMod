namespace DebugMod.Fights;

/// <summary>
/// How a fight is recognised as won. If there are several signals, any of them counts.
/// They should be sent at the killing blow, but many PlayerData bools are only set by the corpse or after a dialogue.
/// </summary>
public sealed class FightVictory
{
    /// <summary>PlayerData bool that becomes true, use nameof() as for the other flags of a fight</summary>
    public string Flag;
    /// <summary>End of the path of an enemy that dies. Bosses with a special death often never count as dead</summary>
    public string Enemy;
    /// <summary>End of the path of a <see cref="BattleScene"/> of which the last wave is beaten, for arenas without a boss</summary>
    public string Battle;
    /// <summary>Event that is sent to all listeners through <see cref="EventRegister"/></summary>
    public string Event;

    /// <summary>End of the path of the object with the FSM <see cref="FsmName"/></summary>
    public string FsmObject;
    public string FsmName;
    /// <summary>FSM bool that becomes true</summary>
    public string FsmBool;
    /// <summary>Used without an FSM bool: states of which one is entered. At least one has to last for longer than a frame</summary>
    public string[] FsmStates = [];

    /// <summary>Seconds between the signal and the restart or the menu</summary>
    public float RestartDelay = 3f;
}