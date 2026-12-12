using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BestiaryIconView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button button;

    public void Bind(Sprite sprite, string name, Color? tint = null)
    {
        icon.sprite = sprite;
        icon.enabled = sprite != null;
        if (tint.HasValue)
            icon.color = tint.Value;
        if (label != null)
            label.text = name;
    }

    public void BindClick(Action onClick) => button.onClick.AddListener(() => onClick());

    public void SetSelected(bool selected)
    {
        button.targetGraphic.GetComponent<GameUiStyledElement>().SetRole(
            selected ? GameUiStyleRole.PrimaryButton : GameUiStyleRole.SecondaryButton);
    }
}
