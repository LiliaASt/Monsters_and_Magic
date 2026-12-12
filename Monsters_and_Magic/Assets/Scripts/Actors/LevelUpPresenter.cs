using UnityEngine;

/// <summary>
/// Presentation-only: listens to the run's level-up event and plays a golden
/// vortex aura around the hero. The actor stays clean of VFX concerns -
/// RunManager only wires the run in, exactly like health bars and damage
/// popups.
/// </summary>
public class LevelUpPresenter : MonoBehaviour
{
    private const float InitialEmission = .82f;
    private const float AfterChoiceEmission = .38f;

    [SerializeField] private GameObject effectPrefab;

    private Run run;
    private VfxEffect effect;
    private bool emitting;
    private bool choiceOpen;
    private float emissionRemaining;

    public void Bind(Run value)
    {
        if (run != null)
            run.LevelUp -= HandleLevelUp;

        run = value;
        run.LevelUp += HandleLevelUp;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.LevelUp -= HandleLevelUp;
    }

    private void Update()
    {
        if (!emitting)
            return;

        emissionRemaining -= Time.unscaledDeltaTime;
        if (choiceOpen || emissionRemaining > 0f)
            return;

        if (effect != null)
            effect.Stop();
        emitting = false;
    }

    public void SetChoiceOpen(bool open)
    {
        if (choiceOpen == open)
            return;

        choiceOpen = open;
        if (open)
            PlayEffect();
        else
            emissionRemaining = Mathf.Max(emissionRemaining, AfterChoiceEmission);
    }

    private void HandleLevelUp(int level)
    {
        PlayEffect();
        emissionRemaining = InitialEmission;
    }

    private void PlayEffect()
    {
        if (effectPrefab == null || (emitting && effect != null))
            return;

        // The emitter stays with the hero while the existing world-space ribbons trail behind him.
        if (effect == null)
            effect = VfxEffect.Attach(effectPrefab, transform).GetComponent<VfxEffect>();

        if (effect != null)
        {
            effect.Play();
            emitting = true;
        }
    }
}
