using System;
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
    [SerializeField] private Image damageCostIcon;
    [SerializeField] private Button damageButton;

    [Header("Здоровье")]
    [SerializeField] private TextMeshProUGUI healthLevelText;
    [SerializeField] private TextMeshProUGUI healthCostText;
    [SerializeField] private Image healthCostIcon;
    [SerializeField] private Button healthButton;

    [Header("Скорость атаки")]
    [SerializeField] private TextMeshProUGUI speedLevelText;
    [SerializeField] private TextMeshProUGUI speedCostText;
    [SerializeField] private Image speedCostIcon;
    [SerializeField] private Button speedButton;

    [Header("Навигация")]
    [SerializeField] private Button backButton;

    internal UpgradeRow DamageUpgrade => new(damageLevelText, damageCostText, damageCostIcon, damageButton);
    internal UpgradeRow HealthUpgrade => new(healthLevelText, healthCostText, healthCostIcon, healthButton);
    internal UpgradeRow SpeedUpgrade => new(speedLevelText, speedCostText, speedCostIcon, speedButton);

    public void SetCrystals(int amount)
    {
        if (crystalsText != null)
            crystalsText.text = amount.ToString();
    }

    public void SetBackButtonClick(Action onClick) => Bind(backButton, onClick);

    private static void Bind(Button button, Action onClick)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke());
    }

    internal readonly struct UpgradeRow
    {
        private readonly TMP_Text levelText;
        private readonly TMP_Text priceText;
        private readonly Image priceIcon;
        private readonly Button button;

        internal UpgradeRow(TMP_Text levelText, TMP_Text priceText, Image priceIcon, Button button)
        {
            this.levelText = levelText;
            this.priceText = priceText;
            this.priceIcon = priceIcon;
            this.button = button;
        }

        internal void Bind(Action onClick) => ShopView.Bind(button, onClick);

        internal void Show(int level, int maxLevel, int? price, int balance)
        {
            if (levelText != null)
                levelText.text = $"Уровень {level} / {maxLevel}";
            if (priceText != null)
                priceText.text = level >= maxLevel ? "МАКС" : price?.ToString() ?? "—";
            if (priceIcon != null)
                priceIcon.gameObject.SetActive(price.HasValue);
            if (button != null)
                button.interactable = price is int amount && balance >= amount;
        }
    }
}
