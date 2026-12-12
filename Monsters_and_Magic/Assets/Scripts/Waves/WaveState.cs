using System.Collections.Generic;
using UnityEngine;

public class WaveState
{
    private readonly List<SpawnGroupConfig> forcedGroups = new();

    public int Number { get; }
    public bool SurviveByTime { get; }
    public float Duration { get; set; }
    public float SpawnInterval { get; set; }
    public int EnemyCount { get; set; }
    public int MaxAlive { get; set; }
    public float GroupChance { get; set; }
    public EnemySpawnTable SpawnTable { get; }
    public SpawnGroupConfig[] Groups { get; }
    public IReadOnlyList<SpawnGroupConfig> ForcedGroups => forcedGroups;

    public WaveState(
        int number,
        float duration,
        float spawnInterval,
        int enemyCount,
        int maxAlive,
        float groupChance,
        EnemySpawnTable spawnTable,
        SpawnGroupConfig[] groups,
        bool surviveByTime = false)
    {
        Number = number;
        SurviveByTime = surviveByTime;
        Duration = duration;
        SpawnInterval = spawnInterval;
        EnemyCount = enemyCount;
        MaxAlive = maxAlive;
        GroupChance = groupChance;
        SpawnTable = spawnTable;
        Groups = groups;
    }

    internal void AddForcedGroup(SpawnGroupConfig group)
    {
        forcedGroups.Add(group);
        if (SurviveByTime)
            return;

        int groupSize = group.TotalCount;
        EnemyCount = Mathf.Max(EnemyCount, groupSize);
        MaxAlive = Mathf.Max(MaxAlive, groupSize);
    }
}
