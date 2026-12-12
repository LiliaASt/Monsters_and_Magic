using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class PauseMenuView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button leaveButton;

    private const float EnterDuration = .17f;
    private const float ExitDuration = .14f;
    private Action resume;
    private Action leave;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private float progress;
    private bool open;
    private bool locked;

    private void Awake()
    {
        restingPosition = panel.anchoredPosition;
        restingScale = panel.localScale;
        continueButton.onClick.AddListener(() => resume?.Invoke());
        leaveButton.onClick.AddListener(() => leave?.Invoke());
        ApplyPose();
    }

    public void SetActions(Action onContinue, Action onLeave)
    {
        resume = onContinue;
        leave = onLeave;
    }

    public void SetOpen(bool value)
    {
        open = value;
        locked = false;
        if (open && !gameObject.activeSelf)
            gameObject.SetActive(true);

        if (!gameObject.activeSelf)
            return;

        ApplyPose();
    }

    public void Lock()
    {
        locked = true;
        group.interactable = false;
    }

    private void Update()
    {
        float target = open ? 1f : 0f;
        if (progress != target)
        {
            float duration = open ? EnterDuration : ExitDuration;
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / duration);
            ApplyPose();
        }

        if (!open && progress <= 0f)
            gameObject.SetActive(false);
    }

    private void ApplyPose()
    {
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        group.alpha = eased;
        group.blocksRaycasts = open || progress > 0f;
        group.interactable = open && !locked && progress >= .95f;
        panel.anchoredPosition = restingPosition + Vector2.down * (24f * (1f - eased));
        panel.localScale = restingScale * Mathf.Lerp(.965f, 1f, eased);
    }
}
