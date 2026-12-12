using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class ScreenSafeArea : MonoBehaviour
{
    private Rect lastRawArea;
    private Vector2Int lastScreen;

    private void OnEnable() => Apply();

    private void Update()
    {
        if (Screen.safeArea != lastRawArea || Screen.width != lastScreen.x || Screen.height != lastScreen.y)
            Apply();
    }

    private void Apply()
    {
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        if (lastScreen.x <= 0 || lastScreen.y <= 0)
            return;

        lastRawArea = Screen.safeArea;
        Vector2 size = lastScreen;
        Rect safe = GetArea(size);
        var area = (RectTransform)transform;
        area.anchorMin = safe.min / size;
        area.anchorMax = safe.max / size;
        area.offsetMin = area.offsetMax = Vector2.zero;
    }

    internal static Rect GetArea(Vector2 displaySize)
    {
        Rect reported = Screen.safeArea;
        Vector2 screen = new(Screen.width, Screen.height);
        if (screen.x <= 0 || screen.y <= 0)
            return new Rect(Vector2.zero, displaySize);

        Vector2 min = Vector2.Max(Vector2.zero, reported.min / screen) * displaySize;
        Vector2 max = Vector2.Min(Vector2.one, reported.max / screen) * displaySize;
        return min.x < max.x && min.y < max.y ? Rect.MinMaxRect(min.x, min.y, max.x, max.y)
            : new Rect(Vector2.zero, displaySize);
    }
}
