using UnityEngine;
using UnityEngine.UI;

public sealed class StatusIconView : MonoBehaviour
{
    [SerializeField] private Image artwork;
    [SerializeField] private Image rim;
    [SerializeField] private Image cooldown;

    private static readonly Color32 Negative = new(239, 91, 104, 255);
    private static readonly Color32 Positive = new(91, 221, 154, 255);

    private StatusEffectConfig displayedConfig;

    private void Awake()
    {
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        cooldown.type = Image.Type.Filled;
        cooldown.fillMethod = Image.FillMethod.Radial360;
        cooldown.fillOrigin = (int)Image.Origin360.Top;
        cooldown.fillClockwise = true;
    }

    public void SetStatus(ActiveStatusEffect status)
    {
        StatusEffectConfig config = status.Config;
        if (displayedConfig != config)
        {
            displayedConfig = config;
            artwork.sprite = config.icon;
            artwork.enabled = artwork.sprite != null;
            rim.color = config.isPositive ? Positive : Negative;
        }

        cooldown.fillAmount = status.RemainingRatio;
    }
}
