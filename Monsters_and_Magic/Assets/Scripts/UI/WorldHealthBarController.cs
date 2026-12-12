using UnityEngine;

[DefaultExecutionOrder(1)]
[RequireComponent(typeof(Canvas))]
public class WorldHealthBarController : MonoBehaviour
{
    [SerializeField] private WorldHealthBarView view;
    [SerializeField] private float verticalGap = 0.15f;
    [SerializeField] private float visibleDuration = 1.25f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float fillSpeed = 4f;
    [SerializeField] private float damageTrailDelay = 0.13f;

    private Health health;
    private SpriteRenderer ownerRenderer;
    private Bounds idleBounds;
    private Camera gameplayCamera;
    private Canvas foregroundCanvas;
    private Vector3 canvasScale;
    private float canvasHalfHeight;
    private float trailValue;
    private float trailStartsAt;
    private float hideAt;
    private float alpha;

    public void BindAboveSprite(Health value, SpriteRenderer renderer)
    {
        Unsubscribe();
        health = value;
        ownerRenderer = renderer;
        idleBounds = renderer != null ? renderer.localBounds : default;
        trailValue = health.Current / health.Max;

        view.SetValue(trailValue, trailValue);
        hideAt = 0f;
        alpha = 0f;
        view.SetAlpha(alpha);

        health.Damaged += HandleChanged;
        health.Restored += HandleChanged;

        foregroundCanvas = GetComponent<Canvas>();
        foregroundCanvas.overrideSorting = true;
        foregroundCanvas.sortingLayerName = "VFX";
        foregroundCanvas.sortingOrder = 100;
        var rect = (RectTransform)transform;
        canvasScale = rect.localScale;
        canvasHalfHeight = rect.rect.height * Mathf.Abs(rect.lossyScale.y) * .5f;
    }

    private void Update()
    {
        if (health == null || alpha == 0f)
            return;

        float now = Time.unscaledTime;
        float target = health.Current / health.Max;
        if (now >= trailStartsAt)
            trailValue = Mathf.MoveTowards(trailValue, target, fillSpeed * Time.unscaledDeltaTime);

        view.SetValue(target, trailValue);

        float targetAlpha = now < hideAt ? 1f : 0f;
        float fadeSpeed = fadeDuration > 0f ? 1f / fadeDuration : 1000f;

        alpha = Mathf.MoveTowards(
            alpha,
            targetAlpha,
            fadeSpeed * Time.unscaledDeltaTime);

        view.SetAlpha(alpha);
    }

    private void LateUpdate()
    {
        if (ownerRenderer != null && alpha > 0f)
            PlaceAboveSprite();
    }

    private void PlaceAboveSprite()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null)
            return;

        Transform visual = ownerRenderer.transform;
        Vector3 up = gameplayCamera.transform.up;
        Vector3 extents = idleBounds.extents;
        float projectedHalfHeight =
            Mathf.Abs(Vector3.Dot(up, visual.TransformVector(Vector3.right * extents.x))) +
            Mathf.Abs(Vector3.Dot(up, visual.TransformVector(Vector3.up * extents.y))) +
            Mathf.Abs(Vector3.Dot(up, visual.TransformVector(Vector3.forward * extents.z)));
        Vector3 top = visual.TransformPoint(0f, idleBounds.center.y, 0f) + up * (projectedHalfHeight + verticalGap + canvasHalfHeight);
        Vector3 viewport = gameplayCamera.WorldToViewportPoint(top);
        float nearClip = gameplayCamera.nearClipPlane;
        foregroundCanvas.enabled = viewport.z > nearClip;
        if (!foregroundCanvas.enabled)
            return;

        // Move only in depth so scenery cannot cover the UI at the same projected position.
        float frontDepth = nearClip + .05f;
        float scale = gameplayCamera.orthographic ? 1f : frontDepth / viewport.z;
        viewport.z = frontDepth;
        transform.SetPositionAndRotation(gameplayCamera.ViewportToWorldPoint(viewport), gameplayCamera.transform.rotation);
        transform.localScale = canvasScale * scale;
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (health == null)
            return;

        health.Damaged -= HandleChanged;
        health.Restored -= HandleChanged;
    }

    private void HandleChanged(float _)
    {
        float target = health.Current / health.Max;
        trailValue = Mathf.Max(target, trailValue);
        trailStartsAt = Time.unscaledTime + damageTrailDelay;
        view.SetValue(target, trailValue);
        alpha = 1f;
        hideAt = Time.unscaledTime + visibleDuration;
        view.SetAlpha(alpha);
    }
}
