using DebugMod.Keybinds;

namespace DebugMod;

public static partial class BindableFunctions
{
    [BindableMethod(name = "HK_CHARMS_GIVEALLCHARMS", category = "HK_CATEGORY_CHARMS")]
    public static void GiveAllCharms()
    {
        for (int id = 1; id <= 40; id++)
        {
            PlayerData.instance.SetBool($"gotCharm_{id}", true);
        }
        SetCharmState(36, RoyalCharmStateKingsoul);
        PlayerData.instance.SetBool(nameof(PlayerData.hasCharm), true);
        PlayerData.instance.CountCharms();

        DebugMod.LogConsole("Giving player all charms");
    }

    internal static void ToggleCharm(int id)
    {
        PlayerData pd = PlayerData.instance;
        if (!pd.GetBool($"gotCharm_{id}"))
        {
            pd.SetBool($"gotCharm_{id}", true);
            if(!PlayerData.instance.hasCharm) pd.SetBool(nameof(PlayerData.hasCharm), true);
        }
        else
        {
            pd.SetBool($"gotCharm_{id}", false);
            if (pd.GetBool($"equippedCharm_{id}"))
            {
                pd.SetBool($"equippedCharm_{id}", false);
                pd.UnequipCharm(id);
                UpdateEquippedCharms();
            }
        }
        pd.CountCharms();
    }

    private const int CharmStateBroken = 1;
    private const int CharmStateUnbreakable = 2;
    private const int RoyalCharmStateKingsoul = 3;
    private const int RoyalCharmStateVoidHeart = 4;
    private const int GrimmchildStateCarefreeMelody = 4;

    private const int VoidHeartCost = 0;
    private const int KingsoulCost = 5;
    private const int CarefreeMelodyCost = 3;
    private const int GrimmchildCost = 2;

    internal static int GetCharmState(int id)
    {
        PlayerData pd = PlayerData.instance;
        return id switch
        {
            23 => pd.fragileHealth_unbreakable ? CharmStateUnbreakable : pd.brokenCharm_23 ? CharmStateBroken : 0,
            24 => pd.fragileGreed_unbreakable ? CharmStateUnbreakable : pd.brokenCharm_24 ? CharmStateBroken : 0,
            25 => pd.fragileStrength_unbreakable ? CharmStateUnbreakable : pd.brokenCharm_25 ? CharmStateBroken : 0,
            36 => pd.royalCharmState,
            40 => pd.grimmChildLevel - 1,
            _ => 0,
        };
    }

    private static void SetCharmState(int id, int state)
    {
        PlayerData pd = PlayerData.instance;
        switch (id)
        {
            case 23:
                pd.SetBool(nameof(PlayerData.brokenCharm_23), state == CharmStateBroken);
                pd.SetBool(nameof(PlayerData.fragileHealth_unbreakable), state == CharmStateUnbreakable);
                break;
            case 24:
                pd.SetBool(nameof(PlayerData.brokenCharm_24), state == CharmStateBroken);
                pd.SetBool(nameof(PlayerData.fragileGreed_unbreakable), state == CharmStateUnbreakable);
                break;
            case 25:
                pd.SetBool(nameof(PlayerData.brokenCharm_25), state == CharmStateBroken);
                pd.SetBool(nameof(PlayerData.fragileStrength_unbreakable), state == CharmStateUnbreakable);
                break;
            case 36:
                pd.SetInt(nameof(PlayerData.royalCharmState), state);
                pd.SetInt(nameof(PlayerData.charmCost_36), state == RoyalCharmStateVoidHeart ? VoidHeartCost : KingsoulCost);
                break;
            case 40:
                pd.SetInt(nameof(PlayerData.grimmChildLevel), state + 1);
                pd.SetInt(nameof(PlayerData.charmCost_40), state == GrimmchildStateCarefreeMelody ? CarefreeMelodyCost : GrimmchildCost);
                break;
        }

        if (pd.GetBool($"equippedCharm_{id}"))
        {
            if (id is 23 or 24 or 25 && state == CharmStateBroken)
            {
                pd.SetBool($"equippedCharm_{id}", false);
                pd.UnequipCharm(id);
            }
            UpdateEquippedCharms();
        }
    }

    internal static void CycleCharm(int id, int stateCount)
    {
        // royalCharmState 0 never happens
        int firstState = id == 36 ? 1 : 0;

        int state = GetCharmState(id);
        if (!PlayerData.instance.GetBool($"gotCharm_{id}"))
        {
            ToggleCharm(id);
            SetCharmState(id, firstState);
        }
        else if (state < stateCount - 1)
        {
            SetCharmState(id, state + 1);
        }
        else
        {
            ToggleCharm(id);
            SetCharmState(id, 0);
        }
    }

    private static void UpdateEquippedCharms()
    {
        PlayerData.instance.CalculateNotchesUsed();
        HeroController.instance.CharmUpdate();
        PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
    }
}