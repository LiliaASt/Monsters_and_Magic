using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class WorldStatusView : MonoBehaviour
{
    [SerializeField] private StatusIconView iconTemplate;
    [SerializeField, Min(0f)] private float verticalGap = 0.33f;
    [SerializeField, Min(0f)] private float spacing = 3f;

    private readonly List<StatusIconView> icons = new();
    private RectTransform row;
    private RectTransform parent;
    private Canvas canvas;
    private Camera gameplayCamera;
    private HeroActor owner;
    private SpriteRenderer ownerRenderer;
    private int visibleCount;

    private void Awake()
    {
        row = (RectTransform)transform;
        parent = row.parent as RectTransform;
        canvas = GetComponentInParent<Canvas>()?.rootCanvas;

        if (iconTemplate != null && iconTemplate.transform.IsChildOf(row))
            iconTemplate.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        HideFrom(0);
    }

    public void Bind(HeroActor hero)
    {
        if (owner == hero)
            return;

        owner = hero;
        ownerRenderer = owner != null ? ActorVisual.FindSprite(owner.transform) : null;

        HideFrom(0);
    }

    private void LateUpdate()
    {
        Health health = owner != null ? owner.Health : null;
        IReadOnlyList<ActiveStatusEffect> statuses = health?.Statuses.Active;
        if (statuses == null || statuses.Count == 0 || health.IsDead || !TryProject(out Vector2 position))
        {
            HideFrom(0);
            return;
        }

        Vector2 size = ((RectTransform)iconTemplate.transform).rect.size;
        Rect bounds = parent.rect;
        if (size.x <= 0f || size.y <= 0f || size.x > bounds.width || size.y > bounds.height)
        {
            HideFrom(0);
            return;
        }

        float widthStep = size.x + spacing;
        float heightStep = size.y + spacing;
        int columns = Mathf.Min(statuses.Count, Mathf.FloorToInt((bounds.width + spacing) / widthStep));
        int rows = Mathf.CeilToInt((float)statuses.Count / columns);
        float halfWidth = (columns * widthStep - spacing) * 0.5f;
        float height = rows * heightStep - spacing;

        row.localPosition = new Vector3(
            Mathf.Clamp(position.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth),
            Mathf.Clamp(position.y, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - height)), 0f);

        for (int i = 0; i < statuses.Count; i++)
        {
            if (i == icons.Count)
            {
                StatusIconView instance = Instantiate(iconTemplate, row);
                var rect = (RectTransform)instance.transform;
                rect.anchorMin = rect.anchorMax = row.pivot;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = size;
                icons.Add(instance);
            }

            StatusIconView icon = icons[i];
            int currentRow = i / columns;
            int slotsInRow = Mathf.Min(columns, statuses.Count - currentRow * columns);
            ((RectTransform)icon.transform).anchoredPosition = new Vector2(
                (i % columns - (slotsInRow - 1) * 0.5f) * widthStep,
                currentRow * heightStep + size.y * 0.5f);
            icon.SetStatus(statuses[i]);
            if (!icon.gameObject.activeSelf)
                icon.gameObject.SetActive(true);
        }

        HideFrom(statuses.Count);
    }

    private bool TryProject(out Vector2 position)
    {
        position = default;
        if (iconTemplate == null || parent == null || canvas == null)
            return false;

        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null)
            return false;

        Vector3 up = gameplayCamera.transform.up;
        Vector3 center = owner.transform.position;
        float height = 1f;
        if (ownerRenderer != null)
        {
            Bounds bounds = ownerRenderer.bounds;
            var upExtents = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            center = bounds.center;
            height = Vector3.Dot(bounds.extents, upExtents);
        }

        Vector3 screenCenter = gameplayCamera.WorldToScreenPoint(center);
        if (screenCenter.z <= 0f || !gameplayCamera.pixelRect.Contains(screenCenter))
            return false;

        Vector3 screenPoint = gameplayCamera.WorldToScreenPoint(center + up * (height + verticalGap));
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, canvasCamera, out position);
    }

    private void HideFrom(int index)
    {
        for (int i = index; i < visibleCount; i++)
            icons[i].gameObject.SetActive(false);

        visibleCount = index;
    }
}
