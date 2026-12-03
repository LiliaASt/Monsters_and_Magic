using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUDView : MonoBehaviour
{
    [Header("Верхний ряд")]
    [SerializeField] private TextMeshProUGUI timerText;      
    [SerializeField] private TextMeshProUGUI killCounterText; 
    [SerializeField] private Button pauseButton;             

    [Header("Под таймером")]
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Slider xpSlider;

    [Header("HP (появляется при уроне)")]
    [SerializeField] private Image healthBarFill;
    [SerializeField] private GameObject healthBarRoot; 
    [SerializeField] private float healthHideDelay = 2f; 

    [Header("Волна (по центру)")]
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private float waveDisplayDuration = 2f;

    private float healthHideTimer = -1f;
    private float waveHideTimer = -1f;

    public void SetTime(float elapsed)
    {
        int minutes = Mathf.FloorToInt(elapsed / 60f);
        int seconds = Mathf.FloorToInt(elapsed % 60f);
        if (timerText != null)
            timerText.text = $"{minutes:00}:{seconds:00}";
    }

    public void SetKills(int kills)
    {
        if (killCounterText != null)
            killCounterText.text = $" {kills}";
    }

    public void SetLevel(int level)
    {
        if (levelText != null)
            levelText.text = $" Lv {level}";
    }

    public void SetXpProgress(float ratio)
    {
        if (xpSlider != null)
            xpSlider.value = Mathf.Clamp01(ratio);
    }

    public void ShowHealth(float ratio)
    {
        if (healthBarRoot != null)
            healthBarRoot.SetActive(true);
        if (healthBarFill != null)
            healthBarFill.fillAmount = Mathf.Clamp01(ratio);
        healthHideTimer = healthHideDelay;
    }

    public void HideHealth()
    {
        if (healthBarRoot != null)
            healthBarRoot.SetActive(false);
        healthHideTimer = -1f;
    }

    public void ShowWave(int waveNumber)
    {
        if (waveText != null)
        {
            waveText.text = $" ВОЛНА {waveNumber}";
            waveText.gameObject.SetActive(true);
            waveHideTimer = waveDisplayDuration;
        }
    }

    public void SetPauseButtonClick(System.Action onClick)
    {
        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    public void UpdateTimers()
    {
        if (healthHideTimer > 0f)
        {
            healthHideTimer -= Time.deltaTime;
            if (healthHideTimer <= 0f)
                HideHealth();
        }

        if (waveHideTimer > 0f)
        {
            waveHideTimer -= Time.deltaTime;
            if (waveHideTimer <= 0f && waveText != null)
                waveText.gameObject.SetActive(false);
        }
    }
}