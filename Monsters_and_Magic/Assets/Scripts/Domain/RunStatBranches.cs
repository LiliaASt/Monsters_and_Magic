using System;
using System.Collections.Generic;

public partial class Run
{
    private const int CommonBranchRank = 2;
    private readonly Dictionary<RunStat, RunStatBranch> commonBranches = new();

    private UpgradeOffer BuildCommonOffer(RunStatUpgrade upgrade)
    {
        int rank = GetStatRank(upgrade.stat) + 1;
        if (rank < CommonBranchRank)
            return new UpgradeOffer(upgrade, rank);

        if (commonBranches.TryGetValue(upgrade.stat, out RunStatBranch selected))
            return new UpgradeOffer(upgrade, rank, selected);

        RunStatBranch first = null;
        foreach (RunStatBranch branch in upgrade.branches ?? Array.Empty<RunStatBranch>())
        {
            if (!CanUseCommonBranch(upgrade, branch))
                continue;

            if (first == null)
                first = branch;
            else if (!ReferenceEquals(first, branch))
                return new UpgradeOffer(upgrade, rank, first, new UpgradeOffer(upgrade, rank, branch));
        }

        return new UpgradeOffer(upgrade, rank, first);
    }

    private bool CanUseCommonBranch(RunStatUpgrade upgrade, RunStatBranch branch)
    {
        return branch != null && !string.IsNullOrWhiteSpace(branch.displayName) &&
            float.IsFinite(branch.primaryMultiplier) && branch.primaryMultiplier is > 0f and <= 2f &&
            float.IsFinite(branch.secondaryPercent) && branch.secondaryPercent is >= 0f and <= .1f &&
            (branch.secondaryPercent == 0f || branch.secondaryStat != upgrade.stat &&
                Enum.IsDefined(typeof(RunStat), branch.secondaryStat) &&
                (branch.secondaryStat != RunStat.BaseAttackSpeed || FindAttack(baseAttack) != null));
    }

    private bool TryChooseCommonOffer(UpgradeOffer offer)
    {
        RunStat stat = offer.Stat.stat;
        RunStatBranch branch = offer.StatBranch;
        if (offer.Rank != GetStatRank(stat) + 1 ||
            (commonBranches.TryGetValue(stat, out RunStatBranch selected) && !ReferenceEquals(selected, branch)))
            return false;

        AcceptDraft(offer);
        statRanks[stat] = offer.Rank;
        if (branch != null)
            commonBranches.TryAdd(stat, branch);

        bool hasSecondary = branch != null && branch.secondaryPercent > 0f;
        if (stat == RunStat.BaseAttackSpeed || hasSecondary && branch.secondaryStat == RunStat.BaseAttackSpeed)
            FindAttack(baseAttack).SetAttackSpeedMultiplier(GetAttackSpeedMultiplier(baseAttack));

        StatUpgraded?.Invoke(stat);
        if (hasSecondary)
            StatUpgraded?.Invoke(branch.secondaryStat);
        return true;
    }

    private float GetCommonBranchAdjustment(RunStat stat)
    {
        float adjustment = 0f;
        foreach (var selection in commonBranches)
        {
            int branchRanks = GetStatRank(selection.Key) - CommonBranchRank + 1;
            RunStatBranch branch = selection.Value;
            if (selection.Key == stat)
                adjustment += (branch.PrimaryGain(statUpgrades[stat]) - statUpgrades[stat].percent) * branchRanks;
            else if (branch.secondaryStat == stat)
                adjustment += branch.secondaryPercent * branchRanks;
        }
        return adjustment;
    }
}
