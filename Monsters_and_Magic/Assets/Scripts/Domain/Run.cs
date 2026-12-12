using System;
using System.Collections.Generic;

public enum RunState
{
    Active,
    Won,
    Lost
}

public partial class Run
{
    public sealed class UpgradeOffer
    {
        public AttackDefinition Definition { get; }
        public RunStatUpgrade Stat { get; }
        public RunStatBranch StatBranch { get; }
        public RunTalent Talent { get; }
        public UpgradeOffer Alternate { get; }
        public bool IsClassTalent { get; }
        public bool IsRankMilestone { get; }
        public int Rank { get; }

        internal UpgradeOffer(AttackDefinition definition, int rank, bool isRankMilestone = false, UpgradeOffer alternate = null)
        {
            Definition = definition;
            Rank = rank;
            IsRankMilestone = isRankMilestone;
            Alternate = alternate;
        }

        internal UpgradeOffer(RunStatUpgrade stat, int rank, RunStatBranch statBranch = null, UpgradeOffer alternate = null)
        {
            Stat = stat;
            Rank = rank;
            StatBranch = statBranch;
            Alternate = alternate;
        }

        internal UpgradeOffer(RunTalent talent, int rank, bool isClassTalent = false, UpgradeOffer alternate = null)
        {
            Talent = talent;
            Rank = rank;
            IsClassTalent = isClassTalent;
            Alternate = alternate;
        }
    }

    public readonly struct TakenUpgrade
    {
        public AttackInstance Attack { get; }
        public AttackDefinition Definition => Attack.Definition;
        public int Count { get; }

        public TakenUpgrade(AttackInstance attack, int count)
        {
            Attack = attack;
            Count = count;
        }
    }

    private const int OfferCount = 3;
    private readonly string id = Guid.NewGuid().ToString("N");
    private readonly StageGoal goal;
    private readonly HashSet<AttackDefinition> availableAttacks = new();
    private readonly Dictionary<AttackDefinition, AttackInstance> attacks = new();
    private readonly Dictionary<RunStat, RunStatUpgrade> statUpgrades = new();
    private readonly Dictionary<RunStat, int> statRanks = new();
    private readonly List<TakenUpgrade> takenUpgrades = new();
    private IReadOnlyList<UpgradeOffer> currentOffers = Array.Empty<UpgradeOffer>();

    public RunState State { get; private set; }
    public int Kills { get; private set; }
    public int Xp { get; private set; }
    public int CrystalsCollected { get; private set; }
    public int Level { get; private set; } = 1;
    public int XpToNext { get; private set; }
    public float Elapsed { get; private set; }
    public StageGoal Goal => goal;
    public bool GoalReached => goal.Reached(Elapsed, Kills);
    public bool RequiresClearing => goal.RequiresClearing;
    public IReadOnlyCollection<AttackInstance> Attacks => attacks.Values;
    public IReadOnlyCollection<RunStatUpgrade> StatUpgrades => statUpgrades.Values;
    public IReadOnlyList<AttackInstance> StartingAttacks { get; }
    public IReadOnlyList<TakenUpgrade> TakenUpgrades { get; }
    public RunTalentState Talents { get; } = new();

    public event Action Won;
    public event Action Lost;
    public event Action<int> LevelUp;
    public event Action<AttackInstance> AttackAdded;
    public event Action<AttackInstance> AttackUpgraded;
    public event Action<RunStat> StatUpgraded;
    public event Action UpgradesChanged;

    private readonly float levelBaseXp;
    private readonly float levelGrowth;
    private readonly int levelLinearGrowthAfter;
    private readonly float levelLinearXpPerLevel;
    private readonly float damageMultiplier;
    private readonly float attackSpeedMultiplier;
    private readonly bool chooseFromAllAttacks;
    private readonly AttackDefinition baseAttack;

    public Run(StageGoal goal, IEnumerable<AttackDefinition> startingAttacks,
        float levelBaseXp = 12f, float levelGrowth = 1.35f,
        IEnumerable<AttackDefinition> availableAttacks = null,
        float damageMultiplier = 1f, float attackSpeedMultiplier = 1f,
        bool chooseFromAllAttacks = false, IEnumerable<RunStatUpgrade> statUpgrades = null,
        AttackDefinition baseAttack = null, IEnumerable<RunTalent> classTalents = null,
        IEnumerable<RunTalent> skillTalents = null, int levelLinearGrowthAfter = 0,
        float levelLinearXpPerLevel = 0f)
    {
        this.goal = goal;
        this.levelBaseXp = float.IsFinite(levelBaseXp) ? Math.Max(1f, levelBaseXp) : 1f;
        this.levelGrowth = float.IsFinite(levelGrowth) ? Math.Max(1f, levelGrowth) : 1f;
        this.levelLinearGrowthAfter = levelLinearGrowthAfter > 0 ? levelLinearGrowthAfter : int.MaxValue;
        this.levelLinearXpPerLevel = float.IsFinite(levelLinearXpPerLevel) ? Math.Max(0f, levelLinearXpPerLevel) : 0f;
        this.damageMultiplier = damageMultiplier;
        this.attackSpeedMultiplier = attackSpeedMultiplier;
        this.chooseFromAllAttacks = chooseFromAllAttacks;
        this.baseAttack = baseAttack;
        XpToNext = ExperienceForNextLevel();
        State = RunState.Active;
        TakenUpgrades = takenUpgrades.AsReadOnly();
        ConfigureTalents(classTalents, skillTalents);

        if (availableAttacks != null)
            foreach (AttackDefinition definition in availableAttacks)
                if (HasRank(definition, 1))
                    this.availableAttacks.Add(definition);

        var startingInstances = new List<AttackInstance>();
        foreach (AttackDefinition definition in startingAttacks)
            if (AddAttack(definition, countAsUpgrade: false))
                startingInstances.Add(attacks[definition]);

        StartingAttacks = startingInstances.AsReadOnly();

        if (statUpgrades != null)
            foreach (RunStatUpgrade upgrade in statUpgrades)
            {
                if (upgrade == null || !Enum.IsDefined(typeof(RunStat), upgrade.stat) ||
                    !float.IsFinite(upgrade.percent) || upgrade.percent <= 0f ||
                    (upgrade.stat == RunStat.BaseAttackSpeed && FindAttack(baseAttack) == null))
                    continue;

                this.statUpgrades.TryAdd(upgrade.stat, upgrade);
            }
    }

    public AttackInstance FindAttack(AttackDefinition definition)
    {
        return definition != null && attacks.TryGetValue(definition, out AttackInstance attack)
            ? attack : null;
    }

    public int GetStatRank(RunStat stat) => statRanks.TryGetValue(stat, out int rank) ? rank : 0;

    public float GetStatBonus(RunStat stat) =>
        (statUpgrades.TryGetValue(stat, out RunStatUpgrade upgrade) ? upgrade.percent * GetStatRank(stat) : 0f) + GetCommonBranchAdjustment(stat);

    public IReadOnlyList<UpgradeOffer> RollUpgrades(Func<int, int> pickIndex, int? level = null)
    {
        currentOffers = Array.Empty<UpgradeOffer>();
        currentBuildSkill = null;
        currentRankMilestone = null;
        currentOfferLevel = level ?? Level;
        if (State != RunState.Active)
            return currentOffers;

        var offers = new List<UpgradeOffer>(OfferCount);
        var common = new List<RunStatUpgrade>(statUpgrades.Values);
        if (common.Count > 0)
            AddCommonOffer();

        var candidates = new List<UpgradeOffer>();
        foreach (AttackDefinition definition in availableAttacks)
            if (FindAttack(definition) == null && HasRank(definition, 1))
                candidates.Add(new UpgradeOffer(definition, 1));

        foreach (AttackInstance attack in attacks.Values)
        {
            int nextRank = attack.Rank + 1;
            if (HasRank(attack.Definition, nextRank))
                candidates.Add(new UpgradeOffer(attack.Definition, nextRank));
        }

        if (chooseFromAllAttacks)
        {
            candidates.Sort((left, right) =>
            {
                int byName = StringComparer.CurrentCulture.Compare(left.Definition.displayName, right.Definition.displayName);
                return byName != 0 ? byName : StringComparer.Ordinal.Compare(left.Definition.id, right.Definition.id);
            });
            offers.AddRange(candidates);
        }
        else if (classTalentPool.Count > 0 || skillTalentPool.Count > 0)
        {
            UpgradeOffer classOffer = RollClassTalent(pickIndex, currentOfferLevel);
            if (classOffer != null)
                offers.Add(classOffer);
            while (offers.Count < OfferCount - 1 && common.Count > 0)
                AddCommonOffer();

            currentRankMilestone = RollRankMilestone(candidates, currentOfferLevel);
            if (currentRankMilestone != null)
                candidates.RemoveAll(offer => IsScheduledRank(offer, currentRankMilestone) ||
                    IsScheduledRank(offer, currentRankMilestone.Alternate));

            currentBuildSkill = RollBuildSkill(candidates, pickIndex, currentOfferLevel);
            if (currentBuildSkill != null)
                offers.Add(currentBuildSkill);
        }
        else
        {
            int count = Math.Min(OfferCount - offers.Count, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int picked = i + pickIndex(candidates.Count - i);
                (candidates[i], candidates[picked]) = (candidates[picked], candidates[i]);
                offers.Add(candidates[i]);
            }
        }

        while (offers.Count < OfferCount && common.Count > 0)
            AddCommonOffer();

        if (currentRankMilestone != null)
            offers.Add(currentRankMilestone);

        currentOffers = offers.AsReadOnly();
        return currentOffers;

        void AddCommonOffer()
        {
            int index = pickIndex(common.Count);
            RunStatUpgrade upgrade = common[index];
            common.RemoveAt(index);
            offers.Add(BuildCommonOffer(upgrade));
        }
    }

    public bool TryChooseUpgrade(UpgradeOffer offer)
    {
        if (State != RunState.Active || offer == null || !IsCurrentOffer(offer))
            return false;

        if (offer.Stat != null)
            return TryChooseCommonOffer(offer);

        if (offer.Talent != null)
        {
            if (!CanTakeTalent(offer.Talent, currentOfferLevel))
                return false;

            AcceptDraft(offer);
            Talents.Add(offer.Talent);
            UpgradesChanged?.Invoke();
            return true;
        }

        AttackInstance attack = FindAttack(offer.Definition);
        if ((attack?.Rank ?? 0) + 1 != offer.Rank || !HasRank(offer.Definition, offer.Rank))
            return false;

        AcceptDraft(offer);
        return attack == null ? AddAttack(offer.Definition) : UpgradeAttack(offer.Definition);
    }

    private bool IsCurrentOffer(UpgradeOffer offer)
    {
        foreach (UpgradeOffer current in currentOffers)
            if (current == offer || current.Alternate == offer)
                return true;

        return false;
    }

    public bool AddAttack(AttackDefinition definition)
    {
        return AddAttack(definition, countAsUpgrade: true);
    }

    private bool AddAttack(AttackDefinition definition, bool countAsUpgrade)
    {
        if (State != RunState.Active || !HasRank(definition, 1) || attacks.ContainsKey(definition))
            return false;

        var instance = new AttackInstance(definition, damageMultiplier: damageMultiplier,
            attackSpeedMultiplier: GetAttackSpeedMultiplier(definition), talents: Talents);
        attacks.Add(definition, instance);
        if (countAsUpgrade)
            RecordUpgrade(instance);

        AttackAdded?.Invoke(instance);
        if (countAsUpgrade)
            UpgradesChanged?.Invoke();

        return true;
    }

    internal AttackStats GetEffectiveStats(AttackDefinition definition, int rank)
    {
        return AttackInstance.CopyStats(definition, rank, damageMultiplier, GetAttackSpeedMultiplier(definition), Talents);
    }

    private float GetAttackSpeedMultiplier(AttackDefinition definition) =>
        definition == baseAttack ? attackSpeedMultiplier * (1f + GetStatBonus(RunStat.BaseAttackSpeed)) : attackSpeedMultiplier;

    public bool UpgradeAttack(AttackDefinition definition)
    {
        if (State != RunState.Active)
            return false;

        AttackInstance instance = FindAttack(definition);
        if (instance == null || !HasRank(definition, instance.Rank + 1) || !instance.TryUpgrade())
            return false;

        RecordUpgrade(instance);
        AttackUpgraded?.Invoke(instance);
        UpgradesChanged?.Invoke();
        return true;
    }

    private static bool HasRank(AttackDefinition definition, int rank)
    {
        return definition != null && definition.ranks != null && rank > 0 && rank <= definition.MaxRank &&
            definition.GetStats(rank) != null;
    }

    private void RecordUpgrade(AttackInstance attack)
    {
        for (int i = 0; i < takenUpgrades.Count; i++)
        {
            TakenUpgrade upgrade = takenUpgrades[i];
            if (upgrade.Attack == attack)
            {
                takenUpgrades[i] = new TakenUpgrade(attack, upgrade.Count + 1);
                return;
            }
        }

        takenUpgrades.Add(new TakenUpgrade(attack, 1));
    }

    public void Tick(float deltaTime)
    {
        if (State != RunState.Active)
            return;

        Elapsed += deltaTime;
    }

    public void Kill()
    {
        if (State != RunState.Active)
            return;

        Kills++;
    }

    public void AddXp(int amount)
    {
        if (State != RunState.Active)
            return;

        Xp += amount;

        // Overflow carries into the next (rescaled) threshold: the bar
        // restarts from the remainder, never losing progress.
        while (Xp >= XpToNext && XpToNext > 0)
        {
            Xp -= XpToNext;
            Level++;
            XpToNext = ExperienceForNextLevel();
            LevelUp?.Invoke(Level);
        }
    }

    private int ExperienceForNextLevel()
    {
        int exponentialLevel = Math.Min(Level, levelLinearGrowthAfter);
        double openingThreshold = levelBaseXp * Math.Pow(levelGrowth, exponentialLevel - 1);
        double lateThreshold = (Level - exponentialLevel) * (double)levelLinearXpPerLevel;
        return (int)Math.Min(int.MaxValue, Math.Ceiling(openingThreshold + lateThreshold));
    }

    public void CollectCrystals(int amount)
    {
        if (State == RunState.Active && amount > 0)
            CrystalsCollected += amount;
    }

    public void Win()
    {
        if (State != RunState.Active)
            return;

        State = RunState.Won;
        Won?.Invoke();
    }

    public void Lose()
    {
        if (State != RunState.Active)
            return;

        State = RunState.Lost;
        Lost?.Invoke();
    }

    public RunResult CreateResult()
    {
        return new RunResult(State, Elapsed, Kills, Xp, CrystalsCollected, id);
    }
}
