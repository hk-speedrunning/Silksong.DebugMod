namespace DebugMod.Fights;

/// <summary>
/// Added to savestates which are made during a fight, so that loading them does not end it
/// </summary>
internal sealed class FightSessionMark
{
    /// <summary>See <see cref="FightSession.ReturnId"/></summary>
    public string ReturnId;
    /// <summary>The name of the fight</summary>
    public string Fight;
    /// <summary>The value of <see cref="PlayerData.IsCurrentCrestTemp"/>, which is missing from savestates</summary>
    public bool CrestTemp;
}