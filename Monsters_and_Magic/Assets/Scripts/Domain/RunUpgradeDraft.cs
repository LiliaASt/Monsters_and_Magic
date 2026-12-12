using System;
using System.Collections.Generic;

public partial class Run
{
    private const int RankMilestoneInterval = 2;
    private const int RareInterval = 3;
    private const int EpicInterval = 5;
    private const int BranchOfferWindow = 3;
    private const int EarlyTalentChance = 5;
    private const int ExpandedSkillChoicesLevel = 13;

    private readonly List<RunTalent> classTalentPool = new();
    private readonly List<RunTalent> skillTalentPool = new();
    private readonly Dictionary<string, RunTalent> talentsById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RunTalent> chosenTalentBranches = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> branchOfferDeadlines = new(StringComparer.Ordinal);
    private readonly Dictionary<AttackDefinition, int> lastRankMilestoneLevels = new();
    private readonly Dictionary<AttackDefinition, int> lastEpicOfferLevels = new();

    private UpgradeOffer lastSkippedSkill;
    private UpgradeOffer currentBuildSkill;
    private UpgradeOffer currentRankMilestone;
    private int currentOfferLevel;

    private void ConfigureTalents(IEnumerable<RunTalent> classTalents, IEnumerable<RunTalent> skillTalents)
    {
        Register(classTalents, classTalentPool);
        Register(skillTalents, skillTalentPool);

        void Register(IEnumerable<RunTalent> entries, List<RunTalent> pool)
        {
            if (entries == null)
                return;

            foreach (RunTalent talent in entries)
                if (talent != null && !string.IsNullOrWhiteSpace(talent.id) &&
                    talentsById.TryAdd(talent.id, talent))
                    pool.Add(talent);
        }
    }

    private bool CanTakeTalent(RunTalent talent, int level)
    {
        if (level < talent.minimumLevel || talent.maxRank > 0 && Talents.GetRank(talent) >= talent.maxRank)
            return false;

        if (!string.IsNullOrEmpty(talent.choiceGroup) && chosenTalentBranches.TryGetValue(talent.choiceGroup, out RunTalent chosen) && chosen != talent)
            return false;

        if (talent.attack != null)
        {
            AttackInstance attack = FindAttack(talent.attack);
            bool isBaseForm = talent.rarity == TalentRarity.Epic && talent.attack == baseAttack;
            if (attack == null || (!isBaseForm && attack.Rank < talent.requiredAttackRank))
                return false;
        }

        if (talent.requiredAttacks != null)
            foreach (AttackDefinition requiredAttack in talent.requiredAttacks)
                if (FindAttack(requiredAttack) == null)
                    return false;

        if (!string.IsNullOrEmpty(talent.prerequisiteTalentId) &&
            (!talentsById.TryGetValue(talent.prerequisiteTalentId, out RunTalent prerequisite) ||
             Talents.GetRank(prerequisite) == 0))
            return false;

        if (!string.IsNullOrEmpty(talent.prerequisiteChoiceGroup) && !chosenTalentBranches.ContainsKey(talent.prerequisiteChoiceGroup))
            return false;

        if (talent.rarity != TalentRarity.Epic)
            return true;

        if (level < EpicInterval || talent.attack == null)
            return false;

        foreach (RunTalent picked in Talents.Ranks.Keys)
            if (picked.rarity == TalentRarity.Epic && picked.attack == talent.attack)
                return false;
        return true;
    }

    private UpgradeOffer RollClassTalent(Func<int, int> pickIndex, int level)
    {
        List<RunTalent> eligible = classTalentPool.FindAll(talent => CanTakeTalent(talent, level));
        if (eligible.Count == 0)
            return null;

        List<RunTalent> combos = eligible.FindAll(talent => Talents.GetRank(talent) == 0 &&
            (talent.requiredAttacks is { Length: > 0 } || !string.IsNullOrEmpty(talent.prerequisiteTalentId) ||
                !string.IsNullOrEmpty(talent.prerequisiteChoiceGroup)));
        List<RunTalent> candidates = combos.Count > 0 ? combos : eligible;
        RunTalent picked = candidates[pickIndex(candidates.Count)];
        RunTalent sibling = string.IsNullOrEmpty(picked.choiceGroup) ? null : eligible.Find(talent => IsSibling(talent, picked));
        UpgradeOffer alternate = sibling == null ? null : TalentOffer(sibling, isClassTalent: true);
        return TalentOffer(picked, isClassTalent: true, alternate: alternate);
    }

    private UpgradeOffer RollRankMilestone(List<UpgradeOffer> candidates, int level)
    {
        if (level < RankMilestoneInterval || level % RankMilestoneInterval != 0)
            return null;

        UpgradeOffer first = candidates.Find(offer => offer.Rank > 1 && offer.Definition == baseAttack)
            ?? FindLeastRecentRank(candidates);
        if (first == null)
            return null;

        UpgradeOffer second = FindLeastRecentRank(candidates, first.Definition);
        UpgradeOffer alternate = second == null ? null : new UpgradeOffer(second.Definition, second.Rank, isRankMilestone: true);
        return new UpgradeOffer(first.Definition, first.Rank, isRankMilestone: true, alternate: alternate);
    }

    private UpgradeOffer FindLeastRecentRank(List<UpgradeOffer> candidates, AttackDefinition excluded = null)
    {
        UpgradeOffer next = null;
        int oldestLevel = int.MaxValue;
        foreach (UpgradeOffer offer in candidates)
        {
            if (offer.Rank <= 1 || offer.Definition == excluded)
                continue;

            lastRankMilestoneLevels.TryGetValue(offer.Definition, out int shownAt);
            if (next == null || shownAt < oldestLevel)
            {
                next = offer;
                oldestLevel = shownAt;
            }
        }

        return next;
    }

    private static bool IsScheduledRank(UpgradeOffer candidate, UpgradeOffer scheduled) =>
        scheduled != null && candidate.Definition == scheduled.Definition && candidate.Rank == scheduled.Rank;

    private UpgradeOffer RollBuildSkill(List<UpgradeOffer> normal, Func<int, int> pickIndex, int level)
    {
        var rare = new List<UpgradeOffer>();
        var epic = new List<RunTalent>();
        foreach (RunTalent talent in skillTalentPool)
        {
            if (!CanTakeTalent(talent, level))
                continue;

            if (talent.rarity == TalentRarity.Epic)
                epic.Add(talent);
            else
                (talent.rarity == TalentRarity.Rare ? rare : normal).Add(TalentOffer(talent));
        }

        if (level % EpicInterval == 0 && epic.Count > 0)
            return RollEpic(epic, pickIndex, level);

        UpgradeOffer primary;
        if ((level % RareInterval == 0 || level % EpicInterval == 0) && rare.Count > 0)
            primary = PickSkillOffer(rare, pickIndex, level);
        else
        {
            // A continuation can appear before the next rarity milestone.
            primary = FindBranchOffer(normal, level) ?? FindBranchOffer(rare, level);
            if (primary == null && epic.Count > 0 && ((normal.Count == 0 && rare.Count == 0) || pickIndex(EarlyTalentChance) == 0))
                return RollEpic(epic, pickIndex, level);
            if (primary == null)
                primary = rare.Count > 0 && (normal.Count == 0 || pickIndex(EarlyTalentChance) == 0)
                    ? PickSkillOffer(rare, pickIndex, level)
                    : PickSkillOffer(normal, pickIndex, level);
        }

        return PairSkillOffer(primary, normal, rare, pickIndex, level);
    }

    private UpgradeOffer PairSkillOffer(UpgradeOffer primary, List<UpgradeOffer> normal, List<UpgradeOffer> rare,
        Func<int, int> pickIndex, int level)
    {
        if (primary == null || primary.Alternate != null)
            return primary;

        RunTalent talent = primary.Talent;
        if (!string.IsNullOrEmpty(talent?.choiceGroup))
        {
            UpgradeOffer sibling = rare.Find(offer => IsSibling(offer.Talent, talent)) ??
                normal.Find(offer => IsSibling(offer.Talent, talent));
            if (sibling != null)
                return TalentOffer(talent, alternate: sibling);
        }

        if (level < ExpandedSkillChoicesLevel)
            return primary;

        AttackDefinition primaryAttack = primary.Talent?.attack ?? primary.Definition;
        List<UpgradeOffer> alternatives = rare.FindAll(DifferentSkill);
        alternatives.AddRange(normal.FindAll(DifferentSkill));
        UpgradeOffer alternate = PickSkillOffer(alternatives, pickIndex, level);
        if (alternate == null)
            return primary;

        return primary.Talent != null
            ? new UpgradeOffer(primary.Talent, primary.Rank, alternate: alternate)
            : new UpgradeOffer(primary.Definition, primary.Rank, alternate: alternate);

        bool DifferentSkill(UpgradeOffer option) => (option.Talent?.attack ?? option.Definition) != primaryAttack;
    }

    private static bool IsSibling(RunTalent candidate, RunTalent talent) =>
        candidate != null && candidate != talent && candidate.choiceGroup == talent.choiceGroup;

    private UpgradeOffer RollEpic(List<RunTalent> epic, Func<int, int> pickIndex, int level)
    {
        var pairs = new List<UpgradeOffer>();
        var seenAttacks = new HashSet<AttackDefinition>();
        foreach (RunTalent form in epic)
        {
            if (!seenAttacks.Add(form.attack))
                continue;

            List<RunTalent> equivalents = epic.FindAll(talent => talent.attack == form.attack);
            int firstIndex = pickIndex(equivalents.Count);
            RunTalent first = equivalents[firstIndex];
            equivalents.RemoveAt(firstIndex);
            UpgradeOffer alternate = equivalents.Count > 0 ? TalentOffer(equivalents[pickIndex(equivalents.Count)]) : null;
            var pair = new UpgradeOffer(first, Talents.GetRank(first) + 1, alternate: alternate);
            if (level == EpicInterval && form.attack == baseAttack)
                return pair;

            pairs.Add(pair);
        }
        if (level >= ExpandedSkillChoicesLevel)
        {
            int leastRecent = int.MaxValue;
            foreach (UpgradeOffer pair in pairs)
                leastRecent = Math.Min(leastRecent, LastEpicOffer(pair));
            pairs.RemoveAll(pair => LastEpicOffer(pair) != leastRecent);
        }

        return PickSkillOffer(pairs, pickIndex, level);
    }

    private int LastEpicOffer(UpgradeOffer offer) =>
        lastEpicOfferLevels.TryGetValue(offer.Talent.attack, out int seenAt) ? seenAt : 0;

    private UpgradeOffer TalentOffer(RunTalent talent, bool isClassTalent = false, UpgradeOffer alternate = null) =>
        new(talent, Talents.GetRank(talent) + 1, isClassTalent, alternate);

    private UpgradeOffer PickSkillOffer(List<UpgradeOffer> candidates, Func<int, int> pickIndex, int level)
    {
        if (candidates.Count == 0)
            return null;

        UpgradeOffer continuation = FindBranchOffer(candidates, level);
        if (continuation != null)
            return continuation;

        List<UpgradeOffer> fresh = candidates.FindAll(offer => !MatchesSkippedSkill(offer));
        List<UpgradeOffer> pool = fresh.Count > 0 ? fresh : candidates;
        return pool[pickIndex(pool.Count)];
    }

    private UpgradeOffer FindBranchOffer(List<UpgradeOffer> candidates, int level)
    {
        UpgradeOffer next = null;
        int earliestDeadline = int.MaxValue;
        foreach (UpgradeOffer offer in candidates)
        {
            RunTalent talent = offer.Talent;
            if (talent == null)
                continue;

            string requirement = talent.prerequisiteTalentId;
            if (string.IsNullOrEmpty(requirement) && !string.IsNullOrEmpty(talent.prerequisiteChoiceGroup) &&
                chosenTalentBranches.TryGetValue(talent.prerequisiteChoiceGroup, out RunTalent parent))
                requirement = parent.id;

            if (string.IsNullOrEmpty(requirement) || !branchOfferDeadlines.TryGetValue(requirement, out int deadline))
                continue;

            // A level-gated follow-up deserves a window even when its parent was picked early.
            deadline = Math.Max(deadline, talent.minimumLevel + BranchOfferWindow);
            if (deadline >= level && deadline < earliestDeadline)
            {
                earliestDeadline = deadline;
                next = offer;
            }
        }
        return next;
    }

    private bool MatchesSkippedSkill(UpgradeOffer offer)
    {
        if (lastSkippedSkill == null)
            return false;
        if (offer.Talent == null)
            return lastSkippedSkill.Talent == null &&
                offer.Definition == lastSkippedSkill.Definition && offer.Rank == lastSkippedSkill.Rank;
        if (offer.Talent.rarity == TalentRarity.Epic && lastSkippedSkill.Talent?.rarity == TalentRarity.Epic)
            return offer.Talent.attack == lastSkippedSkill.Talent.attack;
        return offer.Talent == lastSkippedSkill.Talent;
    }

    private void AcceptDraft(UpgradeOffer picked)
    {
        currentOffers = Array.Empty<UpgradeOffer>();
        if (currentRankMilestone != null)
        {
            lastRankMilestoneLevels[currentRankMilestone.Definition] = currentOfferLevel;
            if (currentRankMilestone.Alternate != null)
                lastRankMilestoneLevels[currentRankMilestone.Alternate.Definition] = currentOfferLevel;
            currentRankMilestone = null;
        }

        if (currentBuildSkill?.Talent?.rarity == TalentRarity.Epic)
            lastEpicOfferLevels[currentBuildSkill.Talent.attack] = currentOfferLevel;

        lastSkippedSkill = picked == currentBuildSkill || picked == currentBuildSkill?.Alternate ? null : currentBuildSkill;
        currentBuildSkill = null;

        RunTalent talent = picked.Talent;
        if (talent == null)
            return;

        branchOfferDeadlines[talent.id] = currentOfferLevel + BranchOfferWindow;
        if (!string.IsNullOrEmpty(talent.choiceGroup))
            chosenTalentBranches.TryAdd(talent.choiceGroup, talent);
    }
}
