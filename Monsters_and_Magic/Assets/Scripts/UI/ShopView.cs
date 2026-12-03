using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopView : MonoBehaviour
{
    [Header("Кристаллы")]
    [SerializeField] private TextMeshProUGUI crystalsText;

    [Header("Урон")]
    [SerializeField] private TextMeshProUGUI damageLevelText;
    [SerializeField] private TextMeshProUGUI damageCostText;
    [SerializeField] private Button damageButton;

    [Header("Здоровье")]
    [SerializeField] private TextMeshProUGUI healthLevelText;
    [SerializeField] private TextMeshProUGUI healthCostText;
    [SerializeField] private Button healthButton;

    [Header("Скорость атаки")]
    [SerializeField] private TextMeshProUGUI speedLevelText;
    [SerializeField] private TextMeshProUGUI speedCostText;
    [SerializeField] private Button speedButton;

    [Header("Навигация")]
    [SerializeField] private Button backButton;

    public void SetCrystals(int amount)
    {
        if (crystalsText != null)
            crystalsText.text = $"Кристаллы: {amount}";
    }

    public void SetDamageUpgrade(int level, int maxLevel, int cost, bool canBuy)
    {
        if (damageLevelText != null)
            damageLevelText.text = $"Урон: {level}/{maxLevel}";
        if (damageCostText != null)
            damageCostText.text = level >= maxLevel ? "МАКС" : $"{cost} кристаллов";
        if (damageButton != null)
            damageButton.interactable = canBuy && level < maxLevel;
    }

    public void SetHealthUpgrade(int level, int maxLevel, int cost, bool canBuy)
    {
        if (healthLevelText != null)
            healthLevelText.text = $"Здоровье: {level}/{maxLevel}";
        if (healthCostText != null)
            healthCostText.text = level >= maxLevel ? "МАКС" : $"{cost} кристаллов";
        if (healthButton != null)
            healthButton.interactable = canBuy && level < maxLevel;
    }

    public void SetSpeedUpgrade(int level, int maxLevel, int cost, bool canBuy)
    {
        if (speedLevelText != null)
            speedLevelText.text = $"Скорость атаки: {level}/{maxLevel}";
        if (speedCostText != null)
            speedCostText.text = level >= maxLevel ? "МАКС" : $"{cost} кристаллов";
        if (speedButton != null)
            speedButton.interactable = canBuy && level < maxLevel;
    }

    public void SetDamageButtonClick(System.Action onClick) => Bind(damageButton, onClick);
    public void SetHealthButtonClick(System.Action onClick) => Bind(healthButton, onClick);
    public void SetSpeedButtonClick(System.Action onClick) => Bind(speedButton, onClick);
    public void SetBackButtonClick(System.Action onClick) => Bind(backButton, onClick);

    private void Bind(Button button, System.Action onClick)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke());
    }
}