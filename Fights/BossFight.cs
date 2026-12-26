using System;
using System.Collections;

namespace DebugMod.Fights;

/// <summary>A fight against a boss, see <see cref="BossFightList"/></summary>
public sealed class BossFight : Fight
{
    /// <summary>The name of the act 3 version, in which the boss is infused with void. Null if there is none</summary>
    public string VoidName;
    /// <summary>
    /// Skips the waves of regular enemies before the boss, null if there are none.
    /// Runs after <see cref="Fight.AfterLoad"/>, unless the player has chosen to fight them
    /// </summary>
    public Func<IEnumerator> SkipWaves;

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
