using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveRules", menuName = "Monsters and Magic/Waves/Wave Rules")]
public class WaveRules : ScriptableObject
{
    public AnimationCurve duration = AnimationCurve.Linear(1f, 30f, 10f, 60f);
    public AnimationCurve spawnInterval = AnimationCurve.Linear(1f, 2f, 10f, 0.5f);
    public AnimationCurve enemyCount = AnimationCurve.Linear(1f, 10f, 10f, 50f);
    public AnimationCurve maxAlive = AnimationCurve.Linear(1f, 5f, 10f, 15f);
    public AnimationCurve groupChance = AnimationCurve.Linear(1f, 0f, 10f, 0.4f);

    [Tooltip("Stop spawns at the end of each timed wave, then clear the surviving enemies. Enemy Count and Group Chance apply to quota waves.")]
    public bool surviveEachWave;
    [Min(0), Tooltip("Ordinary wave arrivals required for each special enemy across edges and portals. Zero disables the ratio.")]
    public int ordinaryPerSpecial;
    [Min(0), Tooltip("Extra edge arrivals whose slots open gradually after the first quarter of a timed wave.")]
    public int timedReinforcementReserve;
    [Min(0f), Tooltip("Seconds between portal events in timed waves. Zero disables timed portals.")]
    public float portalInterval = 18f;
    [Min(1), Tooltip("Maximum number of enemies per portal event in timed waves.")]
    public int portalBatchSize = 3;

    public float interWaveDelay = 2f;
    public GameObject portalPrefab;
    [Min(0f)] public float portalDelay = 1.2f;
    public EnemySpawnTable spawnTable;
    public SpawnGroupConfig[] groups = Array.Empty<SpawnGroupConfig>();
    public WaveModifier[] modifiers = Array.Empty<WaveModifier>();

    internal int TimedEdgeCapacity(int startingCapacity, float elapsed, float waveDuration)
    {
        float reserveProgress = Mathf.InverseLerp(waveDuration * .25f, waveDuration * .9f, elapsed);
        return startingCapacity + Mathf.FloorToInt(reserveProgress * Mathf.Max(0, timedReinforcementReserve));
    }

    public IEnumerable<EnemyConfig> GetEnemyRoster()
    {
        IEnumerable<EnemyConfig> individualSpawns = spawnTable != null
            ? spawnTable.entries.Select(entry => entry.enemy)
            : Enumerable.Empty<EnemyConfig>();
        IEnumerable<SpawnGroupConfig> forcedGroups = modifiers
            .Where(modifier => modifier != null)
            .SelectMany(modifier => modifier.ForcedGroups);
        IEnumerable<EnemyConfig> groupSpawns = groups.Concat(forcedGroups)
            .Where(group => group != null)
            .SelectMany(group => group.entries)
            .Select(entry => entry.enemy);
        return individualSpawns.Concat(groupSpawns).Where(enemy => enemy != null).Distinct();
    }
}
