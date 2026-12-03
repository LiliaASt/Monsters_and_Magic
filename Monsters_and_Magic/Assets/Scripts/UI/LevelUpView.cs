using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUpView : MonoBehaviour
{
    [Header("Корень панели (скрывается/показывается)")]
    [SerializeField] private GameObject panelRoot;

    [Header("Карточка 1")]
    [SerializeField] private Button card1Button;
    [SerializeField] private TextMeshProUGUI card1Title;
    [SerializeField] private TextMeshProUGUI card1Desc;

    [Header("Карточка 2")]
    [SerializeField] private Button card2Button;
    [SerializeField] private TextMeshProUGUI card2Title;
    [SerializeField] private TextMeshProUGUI card2Desc;

    [Header("Карточка 3")]
    [SerializeField] private Button card3Button;
    [SerializeField] private TextMeshProUGUI card3Title;
    [SerializeField] private TextMeshProUGUI card3Desc;

    public void SetCards(
        string title1, string desc1,
        string title2, string desc2,
        string title3, string desc3)
    {
        card1Title.text = title1;
        card1Desc.text = desc1;
        card2Title.text = title2;
        card2Desc.text = desc2;
        card3Title.text = title3;
        card3Desc.text = desc3;
    }

    public void SetCardClicks(System.Action<int> onCardClicked)
    {
        card1Button.onClick.RemoveAllListeners();
        card1Button.onClick.AddListener(() => onCardClicked(0));

        card2Button.onClick.RemoveAllListeners();
        card2Button.onClick.AddListener(() => onCardClicked(1));

        card3Button.onClick.RemoveAllListeners();
        card3Button.onClick.AddListener(() => onCardClicked(2));
    }

    public void Show()
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }
}