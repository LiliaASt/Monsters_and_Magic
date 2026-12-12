using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public class RunManager : MonoBehaviour
{
    private static readonly Func<float> StatusRoll = () => UnityEngine.Random.value;

    [SerializeField] private StageConfig config;
    [SerializeField] private HeroActor hero;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private RunRewardProvider rewardProvider;
    [SerializeField] private CrystalPickup crystalPickupPrefab;
    [SerializeField, Range(0f, 1f)] private float crystalDropChance = .42f;
    [SerializeField, Min(1)] private int crystalDropAmount = 7;
    [SerializeField] private GameObject deathScreen;
    [SerializeField] private GameObject winScreen;

    private readonly StatusEffectSystem statusEffects = new();
    private HeroAnimationPresenter heroAnimation;
    private Run run;

    public Run CurrentRun => run;
    public WaveManager Waves => waveManager;
    public RunCompletion Completion { get; private set; }

    public event Action<RunCompletion> Finished;

    private void Start()
    {
        Hero selectedHero = GameContext.Instance.Player.SelectedHero;
        HeroConfig heroConfig = selectedHero.Config;
        AttackDefinition[] startingAttacks = selectedHero.StartingAttacks.ToArray();
        AttackDefinition[] availableAttacks = heroConfig.availableAttacks ?? Array.Empty<AttackDefinition>();
        var skillTalents = startingAttacks.Concat(availableAttacks)
            .Where(attack => attack != null).Distinct()
            .SelectMany(attack => attack.talents ?? Array.Empty<RunTalent>());
        run = new Run(CreateGoal(), startingAttacks,
            config.levelBaseXp, config.levelGrowth, availableAttacks: availableAttacks,
            damageMultiplier: selectedHero.DamageMultiplier, attackSpeedMultiplier: selectedHero.AttackSpeedMultiplier,
            chooseFromAllAttacks: heroConfig.chooseFromAllAttacks,
            statUpgrades: GameCatalog.Load()?.runStatUpgrades, baseAttack: heroConfig.baseAttack,
            classTalents: heroConfig.classTalents, skillTalents: skillTalents,
            levelLinearGrowthAfter: config.levelLinearGrowthAfter, levelLinearXpPerLevel: config.levelLinearXpPerLevel);
        if (run.StartingAttacks.Count == 0)
            Debug.LogError($"У героя {selectedHero.Id} нет стартовой атаки.", selectedHero.Config);

        hero.Initialize(selectedHero, run, spawner);
        hero.BindStatusEffects(statusEffects);
        heroAnimation = hero.GetComponent<HeroAnimationPresenter>();
        heroAnimation?.Bind(selectedHero);

        run.Won += HandleWon;
        run.Lost += HandleLost;

        spawner.Spawned += HandleSpawned;
        waveManager.WaveCompleted += HandleWaveCompleted;
        waveManager.Completed += HandleWavesCompleted;
        hero.Health.Died += HandleHeroDeath;
        hero.XpCollected += run.AddXp;
        // Presentation wiring stays here (composition root): the hero actor
        // itself knows nothing about level-up effects.
        LevelUpPresenter levelUpPresenter = hero.GetComponent<LevelUpPresenter>();
        levelUpPresenter?.Bind(run);

        waveManager.Initialize(config.Waves, run.Goal is WaveGoal ? config.waveCount : 0);
    }

    private void Update()
    {
        run.Tick(Time.deltaTime);

        if (run.State != RunState.Active)
            return;

        hero.Health.Tick(Time.deltaTime);
        statusEffects.Tick(Time.deltaTime, StatusRoll);

        if (run.State != RunState.Active || run.Goal is WaveGoal)
            return;

        if (!run.GoalReached)
            return;

        waveManager.StopSpawning();

        if (!run.RequiresClearing || spawner.OccupiedCount == 0)
            waveManager.SweepBeforeCompletion(run.Win, animate: spawner.OccupiedCount == 0);
    }

    private StageGoal CreateGoal()
    {
        switch (config.goal)
        {
            case StageGoalType.SurviveTimer:
                return new SurviveGoal(config.surviveSeconds);
            case StageGoalType.CompleteWaves:
                return new WaveGoal();
            default:
                return new KillGoal(config.killQuota);
        }
    }

    private void HandleWavesCompleted()
    {
        if (run.Goal is WaveGoal)
            run.Win();
    }

    private void HandleWaveCompleted(WaveState wave)
    {
        if (wave.SurviveByTime && run.Goal is WaveGoal && waveManager.RemainingWaves == 0)
            hero.Health.SetInvulnerability(this, true); // Finish collecting ground rewards after the survival deadline.
    }

    private void HandleWon()
    {
        Finish(winScreen);
    }

    private void HandleLost()
    {
        Finish(deathScreen, heroAnimation != null ? heroAnimation.PlayDeath() : 0f);
    }

    private void HandleSpawned(EnemyActor enemy)
    {
        enemy.BindStatusEffects(statusEffects);
        if (enemy.Team == CombatTeam.Enemy)
            enemy.Died += HandleEnemyDeath;
    }

    private void HandleEnemyDeath(EnemyActor enemy)
    {
        enemy.Died -= HandleEnemyDeath;
        run.Kill();

        if (run.State == RunState.Active && crystalPickupPrefab != null && crystalDropAmount > 0 &&
            crystalDropChance > 0f && UnityEngine.Random.value <= crystalDropChance)
        {
            CrystalPickup crystal = Instantiate(crystalPickupPrefab, enemy.transform.position, Quaternion.identity);
            crystal.Initialize(run, crystalDropAmount);
            crystal.Scatter();
        }
    }

    private void HandleHeroDeath()
    {
        run.Lose();
    }


    private void Finish(GameObject screen, float revealDelay = 0f)
    {
        hero.CancelCast();
        spawner.CancelCasts();
        statusEffects.Clear();
        waveManager.Stop();
        spawner.Stop();

        if (GameContext.Instance != null)
            GameContext.Instance.MarkProfileDirty();

        RunResult result = run.CreateResult();
        RunRewards rewards = GameContext.Instance.RunCompletion.Complete(result, rewardProvider);

        Completion = new RunCompletion(result, rewards);
        Finished?.Invoke(Completion);

        Time.timeScale = 0f;
        if (revealDelay > 0f)
            StartCoroutine(RevealAfterDelay(screen, revealDelay));
        else
            screen.SetActive(true);
    }

    private static IEnumerator RevealAfterDelay(GameObject screen, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        screen.SetActive(true);
    }
}
