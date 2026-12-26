namespace DebugMod.Fights;

public readonly struct FightQuest(string name, FightQuestState state)
{
    public readonly string Name = name;
    public readonly FightQuestState State = state;
}
