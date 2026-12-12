using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(
    fileName = "RunRewards",
    menuName = "Monsters and Magic/Run Rewards/Provider")]
public class RunRewardProvider : ScriptableObject
{
    [SerializeField] private RunRewardRule[] rules = Array.Empty<RunRewardRule>();
    [SerializeField] private string defeatHint;

    public RunRewards GetRewards(RunResult result)
    {
        Dictionary<ResourceConfig, int> amounts = new();
        var lines = new List<(ResourceAmount Reward, string Reason)>();
        bool hasReasons = false;

        foreach (RunRewardRule rule in rules)
        {
            int amount = rule.GetAmount(result);

            if (amount <= 0)
                continue;

            lines.Add((new ResourceAmount(rule.Resource, amount), rule.Reason));
            hasReasons |= !string.IsNullOrEmpty(rule.Reason);

            if (amounts.TryGetValue(rule.Resource, out int current))
                amounts[rule.Resource] = current + amount;
            else
                amounts.Add(rule.Resource, amount);
        }

        ResourceAmount[] rewards = amounts
            .Select(item => new ResourceAmount(item.Key, item.Value))
            .ToArray();

        return new RunRewards(rewards, hasReasons ? lines : null, defeatHint);
    }
}
