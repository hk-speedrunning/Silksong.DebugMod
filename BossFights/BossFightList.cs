using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DebugMod.Helpers;
using DebugMod.SaveStates;
using GlobalEnums;
using UnityEngine;

namespace DebugMod.BossFights;

/// <summary>
/// All available boss fights. Bosses that have been met before skip their long introduction,
/// so the encountered flags are set wherever that is the case.
/// </summary>
public static class BossFightList
{
    /// <summary>Fights available on the running game version, roughly in the order they are met in the game</summary>
    public static IReadOnlyList<BossFight> All { get; } =
        GetFights().Where(fight => !fight.RequiresSeaOfSorrow || VersionHelper.SeaOfSorrow).SelectMany(WithVoidVersion).ToArray();

    private static IEnumerable<BossFight> WithVoidVersion(BossFight fight) =>
        fight.VoidName == null ? [fight] : [fight, fight.ToVoid()];

    private static BossFight[] GetFights() =>
    [
        #region act 1

        new()
        {
            Name = "Moss Mother", Scene = "Tut_03", Position = new(66f, 17.6f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredMossMother)],
            SetFalse = [nameof(PlayerData.defeatedMossMother)],
            // The arena stays dark until the vines are cut. Without them, nothing blocks the way to the scene in which Hornet
            // collapses at the start of the game
            Opened = ["Moss Vine Cluster", "Moss Vine Cluster (1)", "Weakness Scene"],
            Victory = new() { Flag = nameof(PlayerData.defeatedMossMother) }
        },
        new()
        {
            Name = "Bell Beast", Scene = "Bone_05", ExtraScenes = ["Bone_05_boss"], Position = new(97f, 3.6f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredBellBeast)],
            SetFalse = [nameof(PlayerData.defeatedBellBeast), nameof(PlayerData.bellCentipedeAppeared)],
            Victory = new() { Enemy = "Boss Scene/Bone Beast", Event = "BEAST DEFEATED" }
        },
        new()
        {
            Name = "Lace", Scene = "Bone_East_12", Position = new(85.2f, 7.6f),
            SetTrue = [nameof(PlayerData.encounteredLace1)],
            SetFalse =
            [
                nameof(PlayerData.defeatedLace1), nameof(PlayerData.laceLeftDocks),
                nameof(PlayerData.encounteredLace1Grotto), nameof(PlayerData.visitedCitadel)
            ],
            Victory = new() { Flag = nameof(PlayerData.defeatedLace1) }
        },
        new()
        {
            // The boss scene is only loaded with the Drifter's Cloak
            Name = "Fourth Chorus", Scene = "Bone_East_08", ExtraScenes = ["Bone_East_08_boss_golem"], Position = new(90f, 8.5f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredSongGolem), nameof(PlayerData.hasBrolly)],
            SetFalse = [nameof(PlayerData.defeatedSongGolem)],
            Victory = new() { Flag = nameof(PlayerData.defeatedSongGolem) }
        },
        new()
        {
            Name = "Savage Beastfly", VoidName = "Savage Beastfly (Void)",
            Scene = "Ant_19", Position = new(76f, 34.6f), FacingRight = false,
            SetFalse = [nameof(PlayerData.defeatedBoneFlyerGiant)],
            Victory = new() { Flag = nameof(PlayerData.defeatedBoneFlyerGiant) }
        },
        new()
        {
            Name = "Moorwing", Scene = "Greymoor_08", ExtraScenes = ["Greymoor_08_boss"], Position = new(8.5f, 7f),
            SetTrue = [nameof(PlayerData.encounteredVampireGnatBoss)],
            SetFalse =
            [
                nameof(PlayerData.defeatedVampireGnatBoss), nameof(PlayerData.visitedBellhart),
                nameof(PlayerData.allowVampireGnatInAltLoc)
            ],
            Prepare = MoveCaravanOutOfGreymoor,
            Victory = new() { Flag = nameof(PlayerData.defeatedVampireGnatBoss) }
        },
        new()
        {
            // An entry of its own, since this boss only turns void in another arena
            Name = "Moorwing (Void)", Scene = "Greymoor_05", ExtraScenes = ["Greymoor_05_boss"], Position = new(65.5f, 5.6f),
            FacingRight = false, Act3 = true,
            SetTrue =
            [
                nameof(PlayerData.encounteredVampireGnatBoss), nameof(PlayerData.allowVampireGnatInAltLoc),
                nameof(PlayerData.visitedBellhart), nameof(PlayerData.visitedCitadel)
            ],
            SetFalse = [nameof(PlayerData.defeatedVampireGnatBoss), nameof(PlayerData.greymoor05_clearedOut)],
            Victory = new() { Flag = nameof(PlayerData.defeatedVampireGnatBoss) }
        },
        new()
        {
            Name = "Sister Splinter", Scene = "Shellwood_18", Position = new(28f, 8.9f),
            SetTrue = [nameof(PlayerData.encounteredSplinterQueen)],
            SetFalse = [nameof(PlayerData.defeatedSplinterQueen)],
            AfterLoad = FixSisterSplinterApproach,
            Victory = new() { Flag = nameof(PlayerData.defeatedSplinterQueen) }
        },
        new()
        {
            Name = "Skull Tyrant", VoidName = "Skull Tyrant (Void)",
            Scene = "Bone_15", Position = new(76f, 14.6f),
            // Nuu visits some arenas after the boss has been beaten, unless she was already met there
            SetTrue = [nameof(PlayerData.skullKingAwake), nameof(PlayerData.nuuEncountered_skullKing)],
            SetFalse =
            [
                nameof(PlayerData.skullKingDefeated), nameof(PlayerData.skullKingInvaded),
                nameof(PlayerData.skullKingWillInvade)
            ],
            Victory = new() { Enemy = "Boss Scene/Skull King", Event = "BOSS DEAD" }
        },
        new()
        {
            Name = "Widow", Scene = "Belltown_Shrine", Position = new(49.4f, 9.6f),
            SetTrue = [nameof(PlayerData.encounteredSpinner)],
            SetFalse = [nameof(PlayerData.spinnerDefeated), nameof(PlayerData.bellShrineBellhart)],
            // The flag is only set at the end of the binding sequence that follows
            Victory = new() { Event = "SPINNER DEFEATED" }
        },
        new()
        {
            Name = "Great Conchflies", Scene = "Coral_11", Position = new(50f, 17f),
            SetTrue = [nameof(PlayerData.encounteredCoralDrillers), nameof(PlayerData.nuuEncountered_coralDrillers)],
            SetFalse = [nameof(PlayerData.defeatedCoralDrillers), nameof(PlayerData.coralDrillerSoloReady)],
            Victory = new() { Flag = nameof(PlayerData.defeatedCoralDrillers) }
        },
        new()
        {
            // Has no void version, since the arena marks the boss as defeated in act 3
            Name = "Last Judge", Scene = "Coral_Judge_Arena", Position = new(26.2f, 24.7f),
            SetTrue = [nameof(PlayerData.encounteredLastJudge)],
            SetFalse = [nameof(PlayerData.defeatedLastJudge)],
            Victory = new() { Enemy = "Boss Scene/Last Judge" }
        },
        new()
        {
            Name = "Moss Mother (Weavenest Atla)", VoidName = "Moss Mother (Weavenest Atla, Void)",
            Scene = "Weave_03", Position = new(22f, 20.6f), FacingRight = false,
            // The arena stays dark until this is cut
            Opened = ["Moss Vine Cluster (2)"],
            Victory = new() { Event = "BOSS BATTLE END" }
        },
        new()
        {
            Name = "Phantom", Scene = "Organ_01", Position = new(91.5f, 104.7f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredPhantom)],
            SetFalse = [nameof(PlayerData.defeatedPhantom)],
            // Without health the fight still goes on until the final parry, and the flag is only set long after that
            Victory = new()
            {
                FsmObject = "Boss Scene/Phantom", FsmName = "Control",
                FsmStates = ["Hornet Parry", "Cross Slash End", "Blood Stream", "Death Steam", "Death Explode"]
            }
        },

        #endregion

        #region act 2

        new()
        {
            Name = "Cogwork Dancers", Scene = "Cog_Dancers", ExtraScenes = ["Cog_Dancers_boss"], Position = new(35f, 4.7f),
            SetTrue = [nameof(PlayerData.encounteredCogworkDancers)],
            SetFalse = [nameof(PlayerData.defeatedCogworkDancers)],
            // Not their health, which also reaches zero whenever they are stunned
            Victory = new() { Flag = nameof(PlayerData.defeatedCogworkDancers) }
        },
        new()
        {
            Name = "Trobbio", Scene = "Library_13", Position = new(60.5f, 14.6f),
            SetTrue = [nameof(PlayerData.encounteredTrobbio)],
            SetFalse = [nameof(PlayerData.defeatedTrobbio), nameof(PlayerData.tormentedTrobbioLurking)],
            Victory = new() { Flag = nameof(PlayerData.defeatedTrobbio) }
        },
        new()
        {
            // Starts by talking to Garmond
            Name = "Garmond & Zaza", Scene = "Library_09", Position = new(64.8f, 15.8f),
            SetTrue =
            [
                nameof(PlayerData.garmondInLibrary), nameof(PlayerData.garmondLibrarySeen), nameof(PlayerData.garmondLibraryMet),
                nameof(PlayerData.garmondPurposeConvo), nameof(PlayerData.garmondLibraryOffered)
            ],
            SetFalse = [nameof(PlayerData.garmondInEnclave), nameof(PlayerData.garmondWillAidInForumBattle)],
            Victory = new() { FsmObject = "Garmond Scene/Garmond Fighter", FsmName = "Control", FsmBool = "Defeated" }
        },
        new()
        {
            Name = "Forebrothers Signis & Gron", Scene = "Dock_09", Position = new(54f, 7.6f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredDockForemen)],
            SetFalse = [nameof(PlayerData.defeatedDockForemen)],
            Victory = new() { Flag = nameof(PlayerData.defeatedDockForemen) }
        },
        new()
        {
            Name = "Savage Beastfly (Far Fields)", VoidName = "Savage Beastfly (Far Fields, Void)",
            Scene = "Bone_East_08", ExtraScenes = ["Bone_East_08_boss_beastfly"], Position = new(71.2f, 7.5f),
            SetTrue = [nameof(PlayerData.defeatedSongGolem)],
            SetFalse = [nameof(PlayerData.defeatedBoneFlyerGiantGolemScene)],
            Quests = [new("Beastfly Hunt", BossFightQuestState.Accepted)],
            // The boss is gone once the quest can be turned in
            Prepare = pd => pd.Collectables.SetData("Beastfly Remains", default),
            Victory = new() { Flag = nameof(PlayerData.defeatedBoneFlyerGiantGolemScene) }
        },
        new()
        {
            Name = "The Unravelled", Scene = "Ward_02", ExtraScenes = ["Ward_02_boss"], Position = new(50f, 18.2f),
            // The boss scene is only loaded with the key, or with the hatch that leads out of the arena open
            SetTrue = [nameof(PlayerData.wardBossEncountered), nameof(PlayerData.collectedWardBossKey)],
            SetFalse = [nameof(PlayerData.wardBossDefeated), nameof(PlayerData.wardBossHatchOpened)],
            // The flag is only set after the memory that follows
            Victory = new() { Event = "DEATH STEAM" }
        },
        new()
        {
            // Starts by hitting the gong
            Name = "Disgraced Chef Lugoli", VoidName = "Disgraced Chef Lugoli (Void)",
            Scene = "Dust_Chef", Position = new(32f, 35.7f),
            SetFalse = [nameof(PlayerData.defeatedRoachkeeperChef)],
            SkipWaves = SkipToBossWave,
            Victory = new() { Flag = nameof(PlayerData.defeatedRoachkeeperChef) }
        },
        new()
        {
            Name = "Voltvyrm", Scene = "Coral_29", Position = new(172.2f, 24.6f),
            SetTrue = [nameof(PlayerData.nuuEncountered_zapNest)],
            SetFalse = [nameof(PlayerData.defeatedZapCoreEnemy)],
            Victory = new() { Flag = nameof(PlayerData.defeatedZapCoreEnemy) }
        },
        new()
        {
            Name = "Raging Conchfly", Scene = "Coral_27", Position = new(8f, 33.6f),
            SetTrue = [nameof(PlayerData.encounteredCoralDrillerSolo)],
            SetFalse = [nameof(PlayerData.defeatedCoralDrillerSolo)],
            Victory = new() { Flag = nameof(PlayerData.defeatedCoralDrillerSolo) }
        },
        new()
        {
            Name = "Broodmother", Scene = "Slab_16b", Position = new(52f, 5.6f),
            SetFalse = [nameof(PlayerData.defeatedBroodMother)],
            SkipWaves = SkipToBossWave,
            Victory = new() { Flag = nameof(PlayerData.defeatedBroodMother) }
        },
        new()
        {
            Name = "Second Sentinel", Scene = "Hang_17b", Position = new(2.5f, 5f),
            SetTrue = [nameof(PlayerData.encounteredSongChevalierBoss)],
            SetFalse = [nameof(PlayerData.defeatedSongChevalierBoss)],
            Victory = new() { Enemy = "Boss Scene - To Additive Load/Song Knight" }
        },
        new()
        {
            Name = "Groal the Great", Scene = "Shadow_18", Position = new(33.3f, 15.9f),
            SetFalse = [nameof(PlayerData.DefeatedSwampShaman)],
            SkipWaves = SkipToBossWave,
            // Groal can hold Hornet for almost 4 seconds after the killing blow
            Victory = new() { Flag = nameof(PlayerData.DefeatedSwampShaman), RestartDelay = 4.5f }
        },
        new()
        {
            // Starts by binding at the shrine
            Name = "First Sinner", Scene = "Slab_10b", Position = new(30f, 9.6f),
            SetTrue = [nameof(PlayerData.encounteredFirstWeaver)],
            SetFalse = [nameof(PlayerData.defeatedFirstWeaver)],
            Prepare = PrepareFirstSinner,
            // The flag is only set after the memory that follows
            Victory = new() { Enemy = "Boss Scene/First Weaver" }
        },
        new()
        {
            // Starts by calling Shakra at the pole and talking to her
            Name = "Shakra", Scene = "Greymoor_08", ExtraScenes = ["Greymoor_08_mapper"], Position = new(20f, 4.6f),
            SetTrue = [nameof(PlayerData.defeatedVampireGnatBoss), nameof(PlayerData.mapperSparIntro)],
            Quests = [new("Shakra Final Quest", BossFightQuestState.Completed)],
            Prepare = MoveCaravanOutOfGreymoor,
            // Not the event at the end of the fight, which is also sent when walking away from it
            Victory = new() { FsmObject = "Mapper Spar NPC", FsmName = "Dialogue", FsmBool = "Shakra Defeated" }
        },
        new()
        {
            Name = "Summoned Saviour", Scene = "Bone_Steel_Servant", Position = new(38.3f, 5.1f), FacingRight = false,
            Quests = [new("Steel Sentinel Pt2", BossFightQuestState.NotAccepted)],
            Victory = new() { Enemy = "Battle Scene/Wave 1/Abyss Mass" }
        },
        new()
        {
            Name = "Lace (Cradle)", Scene = "Song_Tower_01", Position = new(49.3f, 101.2f),
            SetTrue = [nameof(PlayerData.encounteredLaceTower)],
            SetFalse = [nameof(PlayerData.defeatedLaceTower), nameof(PlayerData.MelodyLiftCanReturn)],
            AfterLoad = StartCradleLace,
            Victory = new() { Enemy = "Boss Scene/Lace Boss2 New", Event = "LACE FIGHT END" }
        },
        new()
        {
            // Starts with the challenge prompt
            Name = "Grand Mother Silk", Scene = "Cradle_03", Position = new(35.5f, 133.7f),
            SetTrue = [nameof(PlayerData.encounteredSilk)],
            SetFalse = [nameof(PlayerData.soulSnareReady)]
        },

        #endregion

        #region act 3

        new()
        {
            Name = "Bell Eater", Scene = "Bellway_Centipede_Arena", Position = new(125f, 7.6f), Act3 = true,
            SetTrue = [nameof(PlayerData.UnlockedFastTravel)],
            Prepare = PrepareBellEater,
            // Restarts before the roar that stuns Hornet
            Victory = new() { Event = "CENTIPEDE DYING", RestartDelay = 2f }
        },
        new()
        {
            Name = "Tormented Trobbio", Scene = "Library_13", Position = new(60.5f, 14.6f), Act3 = true,
            SetTrue = [nameof(PlayerData.encounteredTormentedTrobbio)],
            SetFalse = [nameof(PlayerData.defeatedTormentedTrobbio), nameof(PlayerData.tormentedTrobbioLurking)],
            Quests = [new("Tormented Trobbio", BossFightQuestState.Accepted)],
            Victory = new() { Enemy = "Boss Scene TormentedTrobbio/Tormented Trobbio" }
        },
        new()
        {
            // Starts by hitting and then talking to Pinstress
            Name = "Pinstress", Scene = "Peak_07", Position = new(32.8f, 88.9f), Act3 = true,
            SetTrue = [nameof(PlayerData.PinstressPeakBattleAccepted)],
            Quests = [new("Pinstress Battle", BossFightQuestState.Accepted)],
            Victory = new() { Enemy = "Pinstress Scene/Pinstress Boss" }
        },
        new()
        {
            Name = "Lost Garmond", Scene = "Coral_33", Position = new(45f, 61.6f), FacingRight = false, Act3 = true,
            SetFalse = [nameof(PlayerData.garmondBlackThreadDefeated)],
            Quests = [new("Garmond Black Threaded", BossFightQuestState.Accepted)],
            Victory = new() { Flag = nameof(PlayerData.garmondBlackThreadDefeated) }
        },
        new()
        {
            Name = "Plasmified Zango", Scene = "Crawl_10", Position = new(48.5f, 9f), FacingRight = false, Act3 = true,
            SetTrue = [nameof(PlayerData.BlueAssistantEnemyEncountered)],
            // The boss has less health the more blood was already extracted from it
            Prepare = pd => pd.BlueAssistantBloodCount = 4,
            Victory = new() { Enemy = "Infected/Blue Assistant" }
        },
        new()
        {
            Name = "Crawfather", Scene = "Room_CrowCourt_02", Position = new(34f, 29.8f),
            SetTrue = [nameof(PlayerData.encounteredCrowCourt)],
            SetFalse = [nameof(PlayerData.defeatedCrowCourt)],
            SkipWaves = SkipToBossWave,
            Victory = new() { Enemy = "Wave 6/Crawfather" }
        },
        new()
        {
            Name = "Crust King Khann", Scene = "Memory_Coral_Tower", Position = new(50f, 551f),
            SetTrue = [nameof(PlayerData.encounteredCoralKing)],
            SetFalse = [nameof(PlayerData.defeatedCoralKing)],
            Victory = new() { Event = "BOSS DEFEATED" }
        },
        new()
        {
            // Starts with the challenge prompt
            Name = "Skarrsinger Karmelita", Scene = "Memory_Ant_Queen", Position = new(170f, 21.7f), FacingRight = false,
            SetFalse = [nameof(PlayerData.defeatedAntQueen)],
            SkipWaves = () => RoomSpecific.DoRoomSpecific("Memory_Ant_Queen", "SkipArena"),
            // Not the end of the battle, which is when the waves are over and the boss appears
            Victory = new() { Enemy = "Boss Scene/Hunter Queen Boss" }
        },
        new()
        {
            Name = "Gurr the Outcast", Scene = "Bone_East_18b", Position = new(172f, 18.2f),
            SetTrue = [nameof(PlayerData.encounteredAntTrapper)],
            SetFalse = [nameof(PlayerData.defeatedAntTrapper)],
            AfterLoad = HideGurr,
            Victory = new() { Enemy = "Boss Scene/Bone Hunter Trapper" }
        },
        new()
        {
            Name = "Shrine Guardian Seth", Scene = "Shellwood_22", Position = new(120f, 6.6f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredSeth)],
            SetFalse = [nameof(PlayerData.defeatedSeth)],
            Victory = new() { Enemy = "Boss Scene/Seth" }
        },
        new()
        {
            Name = "Nyleth", Scene = "Shellwood_11b_Memory", Position = new(28.3f, 116.7f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredFlowerQueen)],
            SetFalse = [nameof(PlayerData.defeatedFlowerQueen)],
            Victory = new() { Enemy = "Boss Scene/Flower Queen Boss" }
        },
        new()
        {
            Name = "Palestag", Scene = "Clover_19", Position = new(5.9f, 12.8f),
            SetTrue = [nameof(PlayerData.encounteredWhiteCloverstag)],
            SetFalse = [nameof(PlayerData.defeatedWhiteCloverstag)],
            Victory = new() { Enemy = "Boss Scene/Cloverstag White Boss" }
        },
        new()
        {
            Name = "Clover Dancers", Scene = "Clover_10", Position = new(80f, 37.6f),
            SetTrue = [nameof(PlayerData.encounteredCloverDancers)],
            SetFalse = [nameof(PlayerData.defeatedCloverDancers)],
            // The other dancer never dies
            Victory = new() { Enemy = "Dancer Control/Dancer A" }
        },
        new()
        {
            Name = "Watcher at the Edge", Scene = "Coral_39", Position = new(160f, 7.6f), FacingRight = false,
            SetTrue = [nameof(PlayerData.wokeGreyWarrior)],
            SetFalse = [nameof(PlayerData.defeatedGreyWarrior)],
            Victory = new() { Enemy = "Coral Warrior Grey" }
        },
        new()
        {
            Name = "Lost Lace", Scene = "Abyss_Cocoon", Position = new(29.2f, 6.8f), Act3 = true,
            SetTrue = [nameof(PlayerData.EncounteredLostLace)],
            AfterLoad = EnterLostLaceArena
        },

        #endregion

        #region sea of sorrow

        new()
        {
            // There is no ground in this arena, Hornet drops into the water
            Name = "Plasmalax", Scene = "Bay_Island_Basement", ExtraScenes = ["Bay_Island_Basement_boss"], Position = new(311f, 20f),
            SetTrue = [nameof(PlayerData.blueWhale_encountered)],
            SetFalse = [nameof(PlayerData.BaySubmersibleDidFirstTravel)],
            Victory = new() { Event = "BOSS DEATH" },
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Dreadclaw", Scene = "Bay_Cave_11", Position = new(152f, 52.8f),
            SetTrue = [nameof(PlayerData.encounteredKelpPirateCrew)],
            SetFalse = [nameof(PlayerData.defeatedKelpPirateCrew)],
            SkipWaves = SkipToBossWave,
            Victory = new() { Enemy = "Wave Final/Bay Pirate Hulk Kelp Variant" },
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Captain Blueblood", Scene = "Bay_01", ExtraScenes = ["Bay_01_boss"], Position = new(103.2f, 10.6f),
            SetTrue = [nameof(PlayerData.UnlockedBaySubmersible), nameof(PlayerData.completedMemory_seafarer)],
            SetFalse = [nameof(PlayerData.defeatedBayTownAssault)],
            SkipWaves = SkipToBossWave,
            // The flag is only set after the dialogue that follows
            Victory = new() { Event = "BOSS DEFEATED" },
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Captain Blueblood (Treasure Island)", Scene = "Bay_Treasure_Island", Position = new(277.1f, 56.9f),
            SetTrue = [nameof(PlayerData.bayPirateBossFinalEncountered)],
            SetFalse = [nameof(PlayerData.upgradedSeafarerCrest)],
            Victory = new() { Event = "BOSS DEFEATED" },
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Abersham the Insatiable", Scene = "Bay_Island_Pillars", Position = new(100.2f, 175.6f),
            SetFalse = [nameof(PlayerData.defeatedBayGull)],
            Victory = new() { Enemy = "Boss Scene/Bay Gull Huge" },
            RequiresSeaOfSorrow = true
        },
        new()
        {
            Name = "Plasmidia", Scene = "Bay_Cave_10", Position = new(47.9f, 12.7f), FacingRight = false,
            SetTrue = [nameof(PlayerData.encounteredBlueAngel)],
            SetFalse = [nameof(PlayerData.defeatedBlueAngel)],
            Victory = new() { Enemy = "Boss Scene/Blue Angel" },
            RequiresSeaOfSorrow = true
        }

        #endregion
    ];

    // The caravan replaces both the boss and Shakra while it is in this room
    private static void MoveCaravanOutOfGreymoor(PlayerData pd)
    {
        if (pd.CaravanTroupeLocation == CaravanTroupeLocations.Greymoor)
        {
            pd.CaravanTroupeLocation = CaravanTroupeLocations.Bone;
        }
    }

    // Every way out leads to the station the Bell Beast is at, which is None if it has never been called
    private static void PrepareBellEater(PlayerData pd)
    {
        if (pd.FastTravelNPCLocation == FastTravelLocations.None)
        {
            pd.FastTravelNPCLocation = FastTravelLocations.Bonetown;
        }
    }

    private static void PrepareFirstSinner(PlayerData pd)
    {
        if (!pd.hasSilkBomb) return;

        // This flag removes the boss, but it is also what unlocks Rune Rage
        ToolItemsData.Data runeRage = pd.Tools.GetData("Silk Bomb");
        runeRage.IsUnlocked = true;
        pd.Tools.SetData("Silk Bomb", runeRage);
        pd.hasSilkBomb = false;
    }

    // The room option for this can't be used, as it runs before the room has reloaded when a fight is restarted
    private static IEnumerator SkipToBossWave()
    {
        BattleScene battleScene = Object.FindAnyObjectByType<BattleScene>();
        if (!battleScene)
        {
            DebugMod.LogError($"No battle found in {GameManager.instance.sceneName}, can't skip to the boss");
            yield break;
        }

        int bossWave = battleScene.waves.Count - 1;

        battleScene.currentWave = bossWave;
        foreach (BattleWave wave in battleScene.waves.Take(bossWave))
        {
            wave.gameObject.SetActive(false);
        }

        // Battles started by an FSM still do so, but those with a trigger ignore it past the first wave
        if (battleScene.TryGetComponent(out Collider2D trigger))
        {
            yield return new WaitUntil(() => !trigger || trigger.IsTouching(DebugMod.RefHeroCollider));
            if (trigger) battleScene.StartBattle();
        }
    }

    // The side Hornet approaches from is decided before the savestate has moved her into position
    private static IEnumerator FixSisterSplinterApproach()
    {
        PlayMakerFSM approaches = Utils.FindFSM("Approaches", "Control");
        if (approaches && approaches.ActiveStateName == "R")
        {
            approaches.SetState("Pause");
        }

        yield break;
    }

    // He only hides after half a second, and until then he deals contact damage at the bottom of the shaft Hornet starts in.
    // Usually that is over long before the player has fallen all the way down
    private static IEnumerator HideGurr()
    {
        PlayMakerFSM gurr = Utils.FindFSM("Bone Hunter Trapper", "Control");
        if (gurr && gurr.ActiveStateName == "Init")
        {
            gurr.SetState("Set HPs");
        }

        yield break;
    }

    // The room sends this by itself, but possibly before Lace listens for it. Does nothing if the fight has already started
    private static IEnumerator StartCradleLace()
    {
        EventRegister.SendEvent("BATTLE START REFIGHT");
        yield break;
    }

    // The arena is set up while Hornet drops in through the entrance
    private static IEnumerator EnterLostLaceArena()
    {
        PlayMakerFSM intro = Utils.FindFSM("Intro Control", "Control");
        PlayMakerFSM entrance = Utils.FindFSM("door_entry", "Control");
        if (!intro || !entrance || intro.ActiveStateName != "Encountered") yield break;

        // Makes the intro wait for Hornet to land
        GameManager.instance.entryGateName = "door_entry";
        intro.SetState("Encountered");

        entrance.SendEvent("START ENTRY");
        yield return null;
        entrance.SendEvent("FINISH ENTRY");
    }
}