using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DebugMod.Helpers;
using UnityEngine;

namespace DebugMod.Fights;

/// <summary>
/// The hardest arenas without a boss, which are fought in the same way as those in <see cref="BossFightList"/>.
/// Most battles start once Hornet walks into them, so she starts right in front of that.
/// </summary>
public static class ArenaFightList
{
    /// <summary>Arenas available on the running game version, roughly in the order they are met in the game</summary>
    public static IReadOnlyList<ArenaFight> All { get; } =
        GetArenas().Where(arena => !arena.RequiresSeaOfSorrow || VersionHelper.SeaOfSorrow).ToArray();

    private static ArenaFight[] GetArenas() =>
    [
        new()
        {
            // Starts by reaching for the item on the table, which Hornet is already standing at
            Name = "Halfway Home Cellar", Scene = "Ant_08", Position = new(44f, 25.6f)
        },
        new()
        {
            // Can only be entered from the right, as the gate on the left is closed until the battle is over.
            // Does not exist in act 3
            Name = "High Halls", Scene = "Hang_04", ExtraScenes = ["Hang_04_boss"], Position = new(46f, 4.6f), FacingRight = false,
            // Without the help of Garmond or Shakra
            SetFalse =
            [
                nameof(PlayerData.hang04Battle), nameof(PlayerData.garmondAidForumBattle),
                nameof(PlayerData.shakraAidForumBattle)
            ]
        },
        new()
        {
            Name = "Whispering Vaults", Scene = "Library_02", Position = new(63.5f, 32.6f),
            SetTrue = [nameof(PlayerData.encounteredLibraryEntryBattle)],
            SetFalse = [nameof(PlayerData.completedLibraryEntryBattle)]
        },
        new()
        {
            // Includes the way up between the chambers, and ends before the climb to Crust King Khann
            Name = "Coral Tower (All Chambers)", Scene = "Memory_Coral_Tower", Position = new(44f, 256.6f),
            Victory = new() { Battle = "Battle Scene Chamber 4" }
        },
        new()
        {
            Name = "Coral Tower (Chamber 1)", Scene = "Memory_Coral_Tower", Position = new(44f, 256.6f),
            Victory = new() { Battle = "Battle Scene Chamber 1" }
        },
        new()
        {
            Name = "Coral Tower (Chamber 2)", Scene = "Memory_Coral_Tower", Position = new(43f, 282.6f),
            Victory = new() { Battle = "Battle Scene Chamber 2" }
        },
        new()
        {
            Name = "Coral Tower (Chamber 3)", Scene = "Memory_Coral_Tower", Position = new(43f, 333.6f),
            Victory = new() { Battle = "Battle Scene Chamber 3" }
        },
        new()
        {
            // There are only platforms above spikes in this chamber, so this is in front of its gate
            Name = "Coral Tower (Chamber 4)", Scene = "Memory_Coral_Tower", Position = new(33f, 359.6f),
            Victory = new() { Battle = "Battle Scene Chamber 4" }
        },
        new()
        {
            Name = "Verdania", Scene = "Clover_04b", Position = new(45f, 18.6f), FacingRight = false,
            SetFalse = [nameof(PlayerData.aspid06_battleComplete), nameof(PlayerData.aspid_04b_wildlifeReturned)]
        },

        #region sea of sorrow

        new()
        {
            // Not from the left, since the battle would start before Hornet has passed the gate there
            Name = "Galleon Mess Hall", Scene = "Bay_Ship_06", Position = new(318f, 77.6f), FacingRight = false,
            SetFalse = [nameof(PlayerData.destroyedBayGalleonEngine)],
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Galleon Engine Room", Scene = "Bay_Ship_08", Position = new(122.5f, 68.6f), FacingRight = false,
            SetFalse = [nameof(PlayerData.destroyedBayGalleonEngine)],
            RequiresSeaOfSorrow = true
        },
        new()
        {
            // The pile of junk is gone once this wish is completed
            Name = "Reeler's Raft", Scene = "Bay_Raft", Position = new(361f, 9.6f),
            Quests = [new("Obtain Lightning Shield", FightQuestState.Accepted)],
            AfterLoad = () => SkipInspection("Quest Folder/Battle Scene/Inspect Region"),
            RequiresSeaOfSorrow = true
        },
        new()
        {
            // Smeebug moves after the attack on the town and dies during these wishes, and the battle is only there before both
            Name = "Scourer's Fort", Scene = "Bay_Fort_12", Position = new(32f, 54.6f),
            SetTrue = [nameof(PlayerData.smeebug_met)],
            SetFalse = [nameof(PlayerData.defeatedBayTownAssault), nameof(PlayerData.armadaDepartedFort)],
            Quests =
            [
                new("Bay Final Treasure 2", FightQuestState.NotAccepted),
                new("Bay Final Treasure Final", FightQuestState.NotAccepted)
            ],
            AfterLoad = SkipSmeebug,
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Crashed Airship", Scene = "Bay_Island_Test", Position = new(698.5f, 9.6f),
            SetTrue = [nameof(PlayerData.upgradedSeafarerCrest), nameof(PlayerData.bayHugeGullChasedFromTavern)],
            SetFalse = [nameof(PlayerData.bayCrashedAirshipBattleCompleted)],
            AfterLoad = () => SkipInspection("airship states/present/Inspect Region Battle Start"),
            RequiresSeaOfSorrow = true
        }

        #endregion
    ];

    // These battles start with a cutscene when something is inspected. Their other way to start is used by the game
    // if Hornet returns after a defeat, and only waits for her to get close
    private static IEnumerator SkipInspection(string path)
    {
        PlayMakerFSM inspection = Utils.FindFSM(path, "Control");
        yield return new WaitUntil(() => !inspection || inspection.ActiveStateName == "Idle");

        if (inspection) inspection.SetState("Refight Ready");
        else DebugMod.LogError($"{path} not found in {GameManager.instance.sceneName}, can't skip the cutscene");
    }

    // This battle follows a long cutscene in which Smeebug dies. It also has a trigger of its own, which the game never enables
    private static IEnumerator SkipSmeebug()
    {
        PlayMakerFSM control = Utils.FindFSM("Bay Smeebug Scene", "State Control");
        yield return new WaitUntil(() => !control || control.ActiveStateName == "Alive");
        if (!control) yield break;

        GameObject alive = control.gameObject.FindChildObject("Alive");
        alive.FindChildObject("Bay Smeebug").SetActive(false);
        alive.FindChildObject("Smeebug NPC Blocker").SetActive(false);

        GameObject battle = alive.FindChildObject("Battle Scene");
        battle.SetActive(true);
        battle.GetComponent<Collider2D>().enabled = true;
    }
}
