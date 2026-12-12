using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class RunTalentState
{
    private static readonly IReadOnlyDictionary<RunTalent, int> EmptyRanks =
        new ReadOnlyDictionary<RunTalent, int>(new Dictionary<RunTalent, int>());

    private Dictionary<RunTalent, int> ranks;
    private IReadOnlyDictionary<RunTalent, int> readOnlyRanks;
    private float lastShieldBlock = float.NegativeInfinity;
    private bool shieldCounterPending;

    public IReadOnlyDictionary<RunTalent, int> Ranks => readOnlyRanks ?? EmptyRanks;
    internal int Revision { get; private set; }

    public int GetRank(RunTalent talent) =>
        talent != null && ranks != null && ranks.TryGetValue(talent, out int rank) ? rank : 0;

    public float Get(TalentEffect effect, AttackDefinition attack)
    {
        float amount = 0f;
        if (ranks != null)
            foreach (var choice in ranks)
                if (choice.Key.effect == effect && choice.Key.attack == attack)
                    amount += choice.Key.amount * choice.Value;

        return amount;
    }

    internal void Add(RunTalent talent)
    {
        if (ranks == null)
        {
            ranks = new Dictionary<RunTalent, int>();
            readOnlyRanks = new ReadOnlyDictionary<RunTalent, int>(ranks);
        }

        ranks[talent] = GetRank(talent) + 1;
        Revision++;
    }

    internal void RecordShieldBlock(float time)
    {
        lastShieldBlock = time;
        shieldCounterPending = true;
    }

    internal bool HasRecentShieldBlock(float time, float window)
    {
        float elapsed = time - lastShieldBlock;
        return window > 0f && elapsed >= 0f && elapsed <= window;
    }

    internal bool TryConsumeShieldBlock(float time, float window)
    {
        if (!shieldCounterPending || !HasRecentShieldBlock(time, window))
            return false;

        shieldCounterPending = false;
        return true;
    }
}
