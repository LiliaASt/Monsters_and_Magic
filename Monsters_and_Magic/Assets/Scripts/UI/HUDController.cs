using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(HUDView))]
public class HUDController : MonoBehaviour
{
    private HUDView view;
    private RunManager runManager;
    private WaveManager waveManager;
    private Run displayedRun;
    private List<(Sprite Icon, int UpgradeCount, AttackInstance Attack)> displayedUpgrades;
    private Health heroHealth;
    private float displayedHealth;
    private float displayedMaxHealth;
    private bool isPaused;
    private bool leavingRun;
    private float scaleBeforePause;

    private void Awake()
    {
        view = GetComponent<HUDView>();
    }

    private void OnEnable()
    {
        runManager = FindFirstObjectByType<RunManager>();
        waveManager = runManager != null ? runManager.Waves : FindFirstObjectByType<WaveManager>();
        view.SetPauseButtonClick(TogglePause);
        view.SetPauseMenuActions(ResumeIfPaused, LeaveRun);
        view.SetPaused(false);
        BindUpgrades(runManager != null ? runManager.CurrentRun : null);

        if (runManager != null)
            runManager.Finished += OnRunFinished;

        if (waveManager != null)
        {
            waveManager.WaveStarted += OnWaveStarted;

            if (waveManager.IsRunning)
                OnWaveStarted(waveManager.CurrentWave);
        }
    }

    private void OnDisable()
    {
        if (waveManager != null)
            waveManager.WaveStarted -= OnWaveStarted;
        if (runManager != null)
            runManager.Finished -= OnRunFinished;

        view.SetStatusOwner(null);
        BindHealth(null);
        BindUpgrades(null);
        view.SetPauseButtonClick(null);
        view.SetPauseMenuActions(null, null);
        ResumeIfPaused();
        leavingRun = false;
    }

    private void Update()
    {
        view.UpdateTimers();

        HeroActor hero = HeroActor.Instance;
        BindHealth(hero != null ? hero.Health : null);
        if (heroHealth != null && (heroHealth.Current != displayedHealth || heroHealth.Max != displayedMaxHealth))
            UpdateHealth();

        Run run = runManager != null ? runManager.CurrentRun : null;
        view.SetStatusOwner(run?.State == RunState.Active ? hero : null);
        BindUpgrades(run);
        if (run == null)
            return;

        switch (run.Goal)
        {
            case SurviveGoal survive:
                view.SetRemainingTime(survive.Remaining(run.Elapsed));
                break;
            case KillGoal kill:
                view.SetRemainingKills(kill.Remaining(run.Kills));
                break;
            case WaveGoal:
                float? remainingTime = waveManager?.RemainingWaveTime;
                view.SetRemainingWaves(
                    waveManager?.RemainingWaves,
                    waveManager?.RemainingEnemies ?? 0,
                    remainingTime is > 0f ? remainingTime : null);
                break;
        }

        view.SetLevel(run.Level);
        view.SetXpProgress(run.XpToNext > 0 ? (float)run.Xp / run.XpToNext : 0f);
    }

    private void BindUpgrades(Run run)
    {
        if (displayedRun == run)
            return;

        if (displayedRun != null)
        {
            displayedRun.UpgradesChanged -= RefreshUpgrades;
            displayedRun.StatUpgraded -= OnStatUpgraded;
        }

        displayedRun = run;
        if (run == null)
        {
            displayedUpgrades = null;
            view.SetUpgrades(null);
            return;
        }

        displayedUpgrades = new List<(Sprite Icon, int UpgradeCount, AttackInstance Attack)>();
        run.UpgradesChanged += RefreshUpgrades;
        run.StatUpgraded += OnStatUpgraded;
        RefreshUpgrades();
    }

    private void OnStatUpgraded(RunStat _) => RefreshUpgrades();

    private void RefreshUpgrades()
    {
        displayedUpgrades.Clear();
        foreach (AttackInstance attack in displayedRun.StartingAttacks)
            displayedUpgrades.Add((attack.Definition.Icon, 0, attack));

        int startingCount = displayedUpgrades.Count;
        foreach (Run.TakenUpgrade upgrade in displayedRun.TakenUpgrades)
        {
            int index = displayedUpgrades.FindIndex(0, startingCount, slot => slot.Attack == upgrade.Attack);
            var item = (upgrade.Definition.Icon, upgrade.Count, upgrade.Attack);
            if (index >= 0)
                displayedUpgrades[index] = item;
            else
                displayedUpgrades.Add(item);
        }

        foreach (RunStatUpgrade upgrade in displayedRun.StatUpgrades)
        {
            int rank = displayedRun.GetStatRank(upgrade.stat);
            if (rank > 0)
                displayedUpgrades.Add((upgrade.icon, rank, null));
        }

        foreach (var choice in displayedRun.Talents.Ranks)
        {
            RunTalent talent = choice.Key;
            Sprite icon = talent.icon != null ? talent.icon : talent.attack?.Icon;
            displayedUpgrades.Add((icon, choice.Value, null));
        }

        view.SetUpgrades(displayedUpgrades);
    }

    private void BindHealth(Health value)
    {
        if (heroHealth == value)
            return;

        if (heroHealth != null)
        {
            heroHealth.Damaged -= OnHeroDamaged;
            heroHealth.Restored -= OnHeroRestored;
        }

        heroHealth = value;
        if (heroHealth == null)
            return;

        heroHealth.Damaged += OnHeroDamaged;
        heroHealth.Restored += OnHeroRestored;
        UpdateHealth();
    }

    private void OnHeroDamaged(float amount)
    {
        UpdateHealth(showBar: true);
    }

    private void OnHeroRestored(float amount)
    {
        UpdateHealth();
    }

    private void UpdateHealth(bool showBar = false)
    {
        displayedHealth = heroHealth.Current;
        displayedMaxHealth = heroHealth.Max;

        if (showBar)
            view.ShowHealth(displayedHealth, displayedMaxHealth);
        else
            view.SetHealth(displayedHealth, displayedMaxHealth);
    }

    private void OnWaveStarted(WaveState wave)
    {
        view.ShowWave(wave.Number);
    }

    private void TogglePause()
    {
        if (leavingRun || runManager == null || runManager.CurrentRun?.State != RunState.Active)
            return;

        if (isPaused)
        {
            ResumeIfPaused();
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        scaleBeforePause = Time.timeScale;
        isPaused = true;
        Time.timeScale = 0f;
        view.SetPaused(true);
    }

    private void LeaveRun()
    {
        GameFlowService flow = GameContext.Instance?.Flow;
        if (!isPaused || leavingRun || flow == null)
            return;

        flow.OpenMenu(keepPausedUntilLoaded: true);
        leavingRun = true;
        view.LockPauseMenu();
    }

    private void OnRunFinished(RunCompletion completion)
    {
        ResumeIfPaused();
    }

    private void ResumeIfPaused()
    {
        if (!isPaused)
            return;

        if (!leavingRun && Time.timeScale == 0f && runManager != null && runManager.CurrentRun?.State == RunState.Active)
            Time.timeScale = scaleBeforePause;

        isPaused = false;
        view.SetPaused(false);
    }
}
