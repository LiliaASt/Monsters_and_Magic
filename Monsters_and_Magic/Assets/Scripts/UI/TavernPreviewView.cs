using UnityEngine;

[RequireComponent(typeof(HeroAnimationPresenter))]
public sealed class TavernPreviewView : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private RectTransform portraitWindow;
    [SerializeField] private RectTransform detailsWindow;
    [SerializeField] private RectTransform backButton;

    private readonly Vector3[] corners = new Vector3[4];
    private HeroAnimationPresenter animationPresenter;
    private Canvas canvas;
    private Vector3 floorPosition;
    private Vector3 authoredScale;
    private Bounds idleBounds;

    private void Awake()
    {
        animationPresenter = GetComponent<HeroAnimationPresenter>();
        canvas = portraitWindow.GetComponentInParent<Canvas>();
        floorPosition = transform.position;
        authoredScale = transform.localScale;
    }

    public void Bind(Hero hero)
    {
        animationPresenter.Bind(hero);
        idleBounds = animationPresenter.GetIdleVisualBounds();
    }

    private void LateUpdate()
    {
        if (idleBounds.size.x <= 0f || idleBounds.max.y <= 0f || viewCamera.pixelHeight <= 0)
            return;

        Rect portraits = ScreenRect(portraitWindow);
        Rect details = ScreenRect(detailsWindow);
        Rect back = ScreenRect(backButton);
        if (details.xMin <= portraits.xMax)
            return;

        float padding = 16f * canvas.scaleFactor;
        float pixelsPerUnit = viewCamera.pixelHeight / (viewCamera.orthographicSize * 2f);
        float halfWidth = idleBounds.extents.x * authoredScale.x * pixelsPerUnit;
        float height = idleBounds.max.y * authoredScale.y * pixelsPerUnit;
        float belowPivot = Mathf.Min(0f, idleBounds.min.y) * authoredScale.y * pixelsPerUnit;

        Vector3 floor = viewCamera.WorldToScreenPoint(floorPosition);
        floor.y = Mathf.Max(floor.y, back.yMax + padding - belowPivot);
        float centerX = back.center.x;

        // The silhouette can fit beside a panel or below it.
        float fitPortraits = Mathf.Max((centerX - portraits.xMax - padding) / halfWidth,
            (portraits.yMin - floor.y - padding) / height);
        float fitDetails = Mathf.Max((details.xMin - centerX - padding) / halfWidth,
            (details.yMin - floor.y - padding) / height);
        float scale = Mathf.Clamp01(Mathf.Min(fitPortraits, fitDetails));

        floor.x = centerX - idleBounds.center.x * authoredScale.x * scale * pixelsPerUnit;
        transform.position = viewCamera.ScreenToWorldPoint(floor);
        transform.localScale = authoredScale * scale;
    }

    private Rect ScreenRect(RectTransform panel)
    {
        panel.GetWorldCorners(corners);
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 min = RectTransformUtility.WorldToScreenPoint(canvasCamera, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(canvasCamera, corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
