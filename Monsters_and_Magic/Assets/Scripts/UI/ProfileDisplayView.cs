using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileDisplayView : MonoBehaviour
{
    [Header("Тексты")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI heroLevelText;
    [SerializeField] private TextMeshProUGUI crystalsText;
    [SerializeField] private TextMeshProUGUI statsText;

    [Header("Кнопки")]
    [SerializeField] private Button backButton;

    public void SetName(string name)
    {
        if (nameText != null)
            nameText.text = $"Имя: {name}";
    }

    public void SetHeroLevel(int level)
    {
        if (heroLevelText != null)
            heroLevelText.text = $"Уровень героя: {level}";
    }

    public void SetCrystals(int amount)
    {
        if (crystalsText != null)
            crystalsText.text = $"Кристаллы: {amount}";
    }

    public void SetStats(int totalRuns, int wins, int deaths, int totalKills)
    {
        if (statsText != null)
            statsText.text = $"Забегов: {totalRuns} | Побед: {wins} | Смертей: {deaths} | Убийств: {totalKills}";
    }

    public void SetBackButtonClick(System.Action onClick)
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}