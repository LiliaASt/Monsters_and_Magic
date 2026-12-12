using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileDisplayView : MonoBehaviour
{
    [Header("Тексты")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI heroLevelText;
    [SerializeField] private TextMeshProUGUI crystalsText;
    [SerializeField] private TextMeshProUGUI aetherText;
    [SerializeField] private TextMeshProUGUI statsText;

    [Header("Кнопки")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button profileTab;
    [SerializeField] private Button bestiaryTab;
    [SerializeField] private GameObject profileDetails;
    [SerializeField] private BestiaryView bestiary;

    public BestiaryView Bestiary => bestiary;

    public void SetName(string name)
    {
        if (nameText != null)
        {
            nameText.gameObject.SetActive(!string.IsNullOrWhiteSpace(name));
            nameText.text = $"Имя: {name}";
        }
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

    public void SetAether(int amount)
    {
        if (aetherText != null)
            aetherText.text = $"Эфир: {amount}";
    }

    public void SetStats(int totalRuns, int wins, int deaths, int totalKills)
    {
        if (statsText != null)
            statsText.text = $"Забеги: {totalRuns}   ·   Победы: {wins}\nПоражения: {deaths}   ·   Побеждено: {totalKills}";
    }

    public void SetBackButtonClick(System.Action onClick)
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    public void BindTabs(Action openProfile, Action openBestiary, bool hasBestiary)
    {
        profileTab.onClick.AddListener(() => openProfile());
        bestiaryTab.onClick.AddListener(() => openBestiary());
        bestiaryTab.interactable = hasBestiary;
    }

    public void ShowBestiary(bool show)
    {
        profileDetails.SetActive(!show);
        bestiary.gameObject.SetActive(show);
        ApplyTabStyle(profileTab, !show);
        ApplyTabStyle(bestiaryTab, show);
    }

    private static void ApplyTabStyle(Button tab, bool active)
    {
        tab.targetGraphic.GetComponent<GameUiStyledElement>().SetRole(
            active ? GameUiStyleRole.PrimaryButton : GameUiStyleRole.SecondaryButton);
    }
}
