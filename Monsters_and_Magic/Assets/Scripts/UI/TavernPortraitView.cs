using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class TavernPortraitView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private Graphic frame;

    private Color frameColor;

    public Image Icon => icon;
    public string HeroId { get; private set; }

    public void Bind(string heroId, Sprite face, Action<string> onSelect)
    {
        HeroId = heroId;
        gameObject.name = $"Portrait {heroId}";
        icon.sprite = face;
        frameColor = frame.color;
        button.onClick.AddListener(() => onSelect(heroId));
    }

    public void SetSelected(bool selected)
    {
        frame.color = selected ? Color.Lerp(frameColor, Color.white, .75f) : frameColor;
    }
}
