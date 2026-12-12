using System.Collections.Generic;

public sealed class RunRewards
{
    public IReadOnlyList<ResourceAmount> Items { get; }
    public IReadOnlyList<(ResourceAmount Reward, string Reason)> Lines { get; }
    public string DefeatHint { get; }

    public RunRewards(
        IReadOnlyList<ResourceAmount> items,
        IReadOnlyList<(ResourceAmount Reward, string Reason)> lines = null,
        string defeatHint = null)
    {
        Items = items;
        Lines = lines;
        DefeatHint = defeatHint;
    }
}
