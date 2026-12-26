namespace DebugMod.Fights;

/// <summary>A fight against waves of regular enemies, see <see cref="ArenaFightList"/></summary>
public sealed class ArenaFight : Fight
{
    public ArenaFight()
    {
        // The name of the battle in nearly every arena
        Victory = new FightVictory { Battle = "Battle Scene" };
    }
}
