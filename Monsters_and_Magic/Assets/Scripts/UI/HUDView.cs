using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class HUDView : MonoBehaviour
{
    [Header("Цель этапа")]
    [SerializeField] private GameObject timerObjective;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject killObjective;
    [SerializeField] private TextMeshProUGUI killCounterText;
    [SerializeField] private GameObject waveObjective;
    [SerializeField] private TextMeshProUGUI waveCounterText;

    [Header("Пауза")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject pauseIcon;
    [SerializeField] private GameObject resumeIcon;
    [SerializeField] private PauseMenuView pauseMenu;

    [Header("Герой и опыт")]
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Image xpRing;
    [SerializeField] private Slider xpSlider;
    [SerializeField] private TakenUpgradeGrid takenUpgradeGrid;
    [SerializeField] private WorldStatusView worldStatuses;

    [Header("Здоровье")]
    [SerializeField] private Image healthBarFill;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private GameObject healthBarRoot;
    [SerializeField, Min(0f)] private float healthHideDelay = 2f;

    [Header("Уведомление о волне")]
    [SerializeField] private WaveNotifier waveNotifier;

    [SerializeField] private CanvasGroup levelNotice;

    private const float LevelNoticeDuration = 1.35f;
    private float healthTimeLeft;
    private float levelNoticeTimeLeft;
    private StageGoalType? displayedObjective;
    private bool displayedTimedWaves;
    private int displayedSeconds = -1;
    private int displayedRemainingEnemies = -1;
    private int? displayedRemainingWaves;
    private int displayedLevel = -1;
    private int displayedHealth = -1;
    private int displayedMaxHealth = -1;
    private UnityAction pauseListener;

    private void Awake()
    {
        UpdateObjectiveVisibility();
        HideHealth();
        if (levelNotice != null)
            levelNotice.alpha = 0f;
    }

    public void SetRemainingTime(float remaining)
    {
        ShowObjective(StageGoalType.SurviveTimer);
        SetTimer(remaining);
    }

    private void SetTimer(float remaining)
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, remaining));
        if (timerText == null || displayedSeconds == seconds)
            return;

        displayedSeconds = seconds;
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }

    public void SetRemainingKills(int remaining)
    {
        ShowObjective(StageGoalType.KillQuota);
        SetEnemyCount(remaining);
    }

    public void SetRemainingWaves(int? remainingWaves, int remainingEnemies = 0, float? remainingTime = null)
    {
        bool newObjective = displayedObjective != StageGoalType.CompleteWaves;
        ShowObjective(StageGoalType.CompleteWaves, remainingTime.HasValue);
        if (remainingTime.HasValue)
            SetTimer(remainingTime.Value);
        else
            SetEnemyCount(remainingEnemies);

        if (waveCounterText == null || !newObjective && displayedRemainingWaves == remainingWaves)
            return;

        displayedRemainingWaves = remainingWaves;
        if (remainingWaves.HasValue)
            waveCounterText.SetText("{0}", Mathf.Max(0, remainingWaves.Value));
        else
            waveCounterText.text = "—";
    }

    private void SetEnemyCount(int remaining)
    {
        int enemies = Mathf.Max(0, remaining);
        if (killCounterText == null || displayedRemainingEnemies == enemies)
            return;

        displayedRemainingEnemies = enemies;
        killCounterText.SetText("{0}", enemies);
    }

    private void ShowObjective(StageGoalType objective, bool timedWaves = false)
    {
        if (displayedObjective == objective && displayedTimedWaves == timedWaves)
            return;

        displayedObjective = objective;
        displayedTimedWaves = timedWaves;
        UpdateObjectiveVisibility();
    }

    private void UpdateObjectiveVisibility()
    {
        SetObjectiveVisible(timerObjective, timerText, displayedObjective == StageGoalType.SurviveTimer || displayedTimedWaves);
        SetObjectiveVisible(killObjective, killCounterText,
            displayedObjective == StageGoalType.KillQuota || displayedObjective == StageGoalType.CompleteWaves && !displayedTimedWaves);
        SetObjectiveVisible(waveObjective, waveCounterText, displayedObjective == StageGoalType.CompleteWaves);
    }

    private static void SetObjectiveVisible(GameObject root, TMP_Text label, bool visible)
    {
        if (root != null)
            root.SetActive(visible);
        else if (label != null)
            label.gameObject.SetActive(visible);
    }

    public void SetLevel(int level)
    {
        if (levelText == null || displayedLevel == level)
            return;

        displayedLevel = level;
        levelText.SetText(xpRing != null ? "{0}" : "Ур. {0}", level);
    }

    public void SetXpProgress(float ratio)
    {
        float progress = Mathf.Clamp01(ratio);
        if (xpRing != null)
            xpRing.fillAmount = progress;
        else if (xpSlider != null)
            xpSlider.value = progress;
    }

    public void SetUpgrades(IReadOnlyList<(Sprite Icon, int UpgradeCount, AttackInstance Attack)> upgrades)
    {
        if (takenUpgradeGrid != null)
            takenUpgradeGrid.SetItems(upgrades);
    }

    public void SetStatusOwner(HeroActor hero)
    {
        if (worldStatuses != null)
            worldStatuses.Bind(hero);
    }

    public void SetHealth(float ratio)
    {
        if (healthBarFill != null && (xpSlider == null || healthBarFill.rectTransform != xpSlider.fillRect))
            healthBarFill.fillAmount = Mathf.Clamp01(ratio);
    }

    public void SetHealth(float current, float max)
    {
        max = Mathf.Max(0f, max);
        current = Mathf.Clamp(current, 0f, max);
        SetHealth(max > 0f ? current / max : 0f);

        int currentHealth = Mathf.CeilToInt(current);
        int maxHealth = Mathf.CeilToInt(max);
        if (healthText == null || (currentHealth == displayedHealth && maxHealth == displayedMaxHealth))
            return;

        displayedHealth = currentHealth;
        displayedMaxHealth = maxHealth;
        healthText.SetText("{0} / {1}", currentHealth, maxHealth);
    }

    public void ShowHealth(float ratio)
    {
        SetHealth(ratio);
        RevealHealth();
    }

    public void ShowHealth(float current, float max)
    {
        SetHealth(current, max);
        RevealHealth();
    }

    private void RevealHealth()
    {
        if (healthBarRoot != null && healthHideDelay > 0f)
        {
            healthBarRoot.SetActive(true);
            healthTimeLeft = healthHideDelay;
        }
    }

    public void HideHealth()
    {
        if (healthBarRoot != null)
            healthBarRoot.SetActive(false);
        healthTimeLeft = 0f;
    }

    public void ShowWave(int waveNumber)
    {
        if (waveNotifier != null)
            waveNotifier.ShowWave(waveNumber);
    }

    public void SetPauseButtonClick(System.Action onClick)
    {
        if (pauseButton == null)
            return;

        if (pauseListener != null)
            pauseButton.onClick.RemoveListener(pauseListener);

        pauseListener = onClick == null ? null : onClick.Invoke;
        if (pauseListener != null)
            pauseButton.onClick.AddListener(pauseListener);
    }

    public void SetPaused(bool paused)
    {
        if (pauseIcon != null)
            pauseIcon.SetActive(!paused);
        if (resumeIcon != null)
            resumeIcon.SetActive(paused);
        if (pauseMenu != null)
            pauseMenu.SetOpen(paused);
    }

    public void SetPauseMenuActions(System.Action resume, System.Action leave)
    {
        if (pauseMenu != null)
            pauseMenu.SetActions(resume, leave);
    }

    public void LockPauseMenu()
    {
        if (pauseMenu != null)
            pauseMenu.Lock();
    }

    public void ShowLevelNotice()
    {
        if (levelNotice == null)
            return;

        levelNoticeTimeLeft = LevelNoticeDuration;
        levelNotice.alpha = 0f;
    }

    public void UpdateTimers()
    {
        float deltaTime = Time.unscaledDeltaTime;

        if (healthTimeLeft > 0f)
        {
            healthTimeLeft -= deltaTime;
            if (healthTimeLeft <= 0f)
                HideHealth();
        }

        if (levelNoticeTimeLeft > 0f)
        {
            levelNoticeTimeLeft -= deltaTime;
            levelNotice.alpha = WaveNotifier.Opacity(levelNoticeTimeLeft, LevelNoticeDuration);
        }
    }
}
