using System;
using UnityEngine;

public enum RunStat
{
    MaxHealth,
    Regeneration,
    MoveSpeed,
    BaseAttackSpeed,
    Armor
}

[Serializable]
public sealed class RunStatUpgrade
{
    public RunStat stat;
    [Min(0f)] public float percent;
    public Sprite icon;
    [SerializeField] private Sprite cardArt;
    public RunStatBranch[] branches = Array.Empty<RunStatBranch>();

    public Sprite CardArt => cardArt != null ? cardArt : icon;
}

[Serializable]
public sealed class RunStatBranch
{
    public string displayName;
    [Range(0f, 2f)] public float primaryMultiplier = 1f;
    public RunStat secondaryStat;
    [Range(0f, .1f)] public float secondaryPercent;

    public float PrimaryGain(RunStatUpgrade upgrade) => upgrade.percent * primaryMultiplier;
}
