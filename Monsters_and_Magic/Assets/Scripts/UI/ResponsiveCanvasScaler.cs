using UnityEngine;
using UnityEngine.UI;

public sealed class ResponsiveCanvasScaler : CanvasScaler
{
    public static Vector2 ReferenceSize => new(1080f, 1200f);

    private Canvas owner;

    protected override void OnEnable()
    {
        owner = GetComponent<Canvas>();
        base.OnEnable();
    }

    protected override void HandleScaleWithScreenSize()
    {
        Vector2 screen = owner.renderingDisplaySize;
        if (screen.x <= 0f || screen.y <= 0f)
            return;

        Vector2 available = owner.targetDisplay == 0 ? ScreenSafeArea.GetArea(screen).size : screen;
        SetScaleFactor(ScaleForSafeArea(available));
        SetReferencePixelsPerUnit(referencePixelsPerUnit);
    }

    internal static float ScaleForSafeArea(Vector2 available) =>
        Mathf.Min(available.x / ReferenceSize.x, available.y / ReferenceSize.y);
}
