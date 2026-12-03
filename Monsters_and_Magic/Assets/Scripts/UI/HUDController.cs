using UnityEngine;

[RequireComponent(typeof(HUDView))]
public class HUDController : MonoBehaviour
{
    private HUDView view;
    private RunManager runManager;
    private WaveManager waveManager;
    private Run run;
    private bool isPaused = false;

    private void Awake()
    {
        view = GetComponent<HUDView>();
    }

    private void Start()
    {
        runManager = FindFirstObjectByType<RunManager>();
        waveManager = FindFirstObjectByType<WaveManager>();

        view.SetPauseButtonClick(TogglePause);

        if (waveManager != null)
            waveManager.WaveStarted += OnWaveStarted;
    }

    private void OnDestroy()
    {
        if (waveManager != null)
            waveManager.WaveStarted -= OnWaveStarted;
    }

    private void Update()
    {
        view.UpdateTimers();

        if (isPaused) return;

        run ??= runManager.CurrentRun;
        if (run == null)
            return;

        view.SetTime(run.Elapsed);
        view.SetKills(run.Kills);
        view.SetLevel(run.Level);
        view.SetXpProgress(run.XpToNext > 0 ? (float)run.Xp / run.XpToNext : 0f);

        var heroActor = HeroActor.Instance;
        if (heroActor != null && heroActor.Health != null)
        {
            heroActor.Health.Damaged += OnHeroDamaged;
        }
    }

    private void OnHeroDamaged(float amount)
    {
        var heroActor = HeroActor.Instance;
        if (heroActor == null || heroActor.Health == null)
            return;

        float ratio = heroActor.Health.Current / heroActor.Hero.MaxHealth;
        view.ShowHealth(ratio);
    }

    private void OnWaveStarted(WaveState wave)
    {
        view.ShowWave(wave.Number);
    }

    private void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        Debug.Log(isPaused ? "Игра на паузе" : "Игра возобновлена");
    }
}