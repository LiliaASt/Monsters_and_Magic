using System;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class EnemySpawnEntry
{
    internal const float DefaultPackSpacing = .55f;

    public EnemyConfig enemy;
    public AnimationCurve weight = AnimationCurve.Constant(1f, 100f, 1f);
    [Min(1)] public int packSize = 1;
    [Min(.1f)] public float packSpacing = DefaultPackSpacing;
    [Tooltip("Divide this timed arrival between two edges whenever at least two slots are available.")]
    public bool splitAcrossEdges;

    public float GetWeight(int waveNumber)
    {
        return Mathf.Max(0f, weight.Evaluate(waveNumber));
    }
}

[CreateAssetMenu(fileName = "EnemySpawnTable", menuName = "Monsters and Magic/Waves/Enemy Spawn Table")]
public class EnemySpawnTable : ScriptableObject
{
    public EnemySpawnEntry[] entries;

    public EnemyConfig Pick(int waveNumber) => PickEntry(waveNumber).enemy;

    public EnemySpawnEntry PickEntry(int waveNumber)
    {
        float total = 0f;

        foreach (EnemySpawnEntry entry in entries)
            total += entry.GetWeight(waveNumber);

        if (total <= 0f)
            return entries[0];

        float roll = Random.value * total;

        foreach (EnemySpawnEntry entry in entries)
        {
            roll -= entry.GetWeight(waveNumber);

            if (roll <= 0f)
                return entry;
        }

        return entries[entries.Length - 1];
    }

    internal EnemySpawnEntry PickTimedEntry(int waveNumber, bool isSpecial)
    {
        if (entries == null)
            return null;

        float total = 0f;
        foreach (EnemySpawnEntry entry in entries)
            total += EligibleWeight(entry);
        if (total <= 0f)
            return null;

        float roll = Random.value * total;
        EnemySpawnEntry fallback = null;
        foreach (EnemySpawnEntry entry in entries)
        {
            float weight = EligibleWeight(entry);
            if (weight <= 0f)
                continue;

            roll -= weight;
            if (roll <= 0f)
                return entry;
            fallback = entry;
        }

        return fallback;

        float EligibleWeight(EnemySpawnEntry entry) =>
            entry?.enemy != null && entry.enemy.prefab != null && entry.enemy.isSpecial == isSpecial
                ? entry.GetWeight(waveNumber) : 0f;
    }
}
