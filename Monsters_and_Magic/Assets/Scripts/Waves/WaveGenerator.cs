using UnityEngine;

public class WaveGenerator
{
    public WaveState Create(int waveNumber, WaveRules rules)
    {
        WaveState wave = new WaveState(
            waveNumber,
            Mathf.Max(0f, rules.duration.Evaluate(waveNumber)),
            rules.spawnInterval.Evaluate(waveNumber),
            Mathf.Max(1, Mathf.RoundToInt(rules.enemyCount.Evaluate(waveNumber))),
            Mathf.Max(1, Mathf.RoundToInt(rules.maxAlive.Evaluate(waveNumber))),
            Mathf.Clamp01(rules.groupChance.Evaluate(waveNumber)),
            rules.spawnTable,
            rules.groups,
            rules.surviveEachWave);

        foreach (WaveModifier modifier in rules.modifiers)
        {
            if (modifier != null && modifier.Applies(waveNumber))
                modifier.Apply(wave);
        }

        wave.SpawnInterval = Mathf.Max(0.01f, wave.SpawnInterval);

        if (!wave.SurviveByTime)
        {
            int forcedEnemies = 0;
            foreach (SpawnGroupConfig group in wave.ForcedGroups)
                forcedEnemies += group.TotalCount;
            wave.EnemyCount = Mathf.Max(wave.EnemyCount, forcedEnemies);
        }

        return wave;
    }
}
