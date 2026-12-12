using UnityEngine;

public enum StageGoalType
{
    KillQuota,
    SurviveTimer,
    CompleteWaves
}

[CreateAssetMenu(fileName = "Stage", menuName = "Monsters and Magic/Stage")]
public class StageConfig : ScriptableObject
{
    public StageGoalType goal = StageGoalType.CompleteWaves;
    public int killQuota = 20;
    public float surviveSeconds = 60f;

    [Tooltip("Full location package (map + waves). Overrides waveRules when set.")]
    public LocationConfig location;

    public WaveRules waveRules;

    public WaveRules Waves => location != null ? location.waves : waveRules;

    [Min(0)]
    public int waveCount = 6;

    [Header("Этапное развитие")]
    [Min(1f), Tooltip("Опыт для перехода с первого уровня на второй.")]
    public float levelBaseXp = 12f;

    [Min(1f), Tooltip("Множитель порога опыта на ранних уровнях.")]
    public float levelGrowth = 1.35f;

    [Min(0), Tooltip("Последний уровень с экспоненциальным порогом. Ноль оставляет экспоненциальный рост на весь забег.")]
    public int levelLinearGrowthAfter;

    [Min(0f), Tooltip("На сколько растёт порог опыта за каждый уровень после перехода к линейному росту.")]
    public float levelLinearXpPerLevel;
}
