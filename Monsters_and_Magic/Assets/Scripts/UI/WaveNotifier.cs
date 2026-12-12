using TMPro;
using UnityEngine;

public class WaveNotifier : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField, Min(.8f)] private float duration = 2.45f;

    private const float EnterDuration = .24f;
    private const float ExitDuration = .38f;
    private RectTransform rect;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private float elapsed;
    private bool showing;

    private void Awake()
    {
        rect = (RectTransform)transform;
        restingPosition = rect.anchoredPosition;
        restingScale = rect.localScale;
        SetOpacity(0f);
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void ShowWave(int waveNumber)
    {
        if (waveText == null)
            return;

        waveText.SetText("Волна {0}", waveNumber);
        elapsed = 0f;
        showing = true;
        ApplyPose();
    }

    private void Update()
    {
        if (!showing || Time.timeScale <= 0f)
            return;

        elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
        ApplyPose();
        showing = elapsed < duration;
    }

    private void ApplyPose()
    {
        float enter = Mathf.SmoothStep(0f, 1f, elapsed / EnterDuration);
        float exit = Mathf.SmoothStep(0f, 1f, (elapsed - duration + ExitDuration) / ExitDuration);
        rect.anchoredPosition = restingPosition + Vector2.up * (-34f * (1f - enter) + 22f * exit);
        rect.localScale = restingScale * Mathf.Lerp(.92f, 1f, enter);
        SetOpacity(enter * (1f - exit));
    }

    private void SetOpacity(float opacity)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = opacity;
        else if (waveText != null)
            waveText.alpha = opacity;
    }

    internal static float Opacity(float timeLeft, float duration)
    {
        float fadeIn = Mathf.SmoothStep(0f, 1f, (duration - timeLeft) / 0.12f);
        float fadeOut = Mathf.SmoothStep(0f, 1f, timeLeft / 0.22f);
        return Mathf.Min(fadeIn, fadeOut);
    }
}
