using UnityEngine;
using UnityEngine.UI;

public class WorldHealthBarView : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private Image damageTrail;
    [SerializeField] private CanvasGroup canvasGroup;

    public void SetValue(float value, float trailValue)
    {
        fill.fillAmount = Mathf.Clamp01(value);
        damageTrail.fillAmount = Mathf.Clamp01(trailValue);
    }

    public void SetAlpha(float value)
    {
        canvasGroup.alpha = value;
    }
}
