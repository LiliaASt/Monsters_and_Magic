using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
internal sealed class SceneLoadingView : MonoBehaviour
{
    private const float FadeSeconds = .16f;

    private AsyncOperation operation;
    private CanvasGroup visibility;
    private RectTransform progress;
    private EventSystem eventSystem;
    private bool sendsNavigation;

    internal static SceneLoadingView Create(GameUiTheme theme)
    {
        var root = new GameObject("Scene loading screen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster), typeof(ResponsiveCanvasScaler));
        DontDestroyOnLoad(root);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        foreach (SortingLayer layer in SortingLayer.layers)
            if (layer.value > SortingLayer.GetLayerValueFromID(canvas.sortingLayerID))
                canvas.sortingLayerID = layer.id;
        canvas.sortingOrder = short.MaxValue;

        var scaler = root.GetComponent<ResponsiveCanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ResponsiveCanvasScaler.ReferenceSize;

        var view = root.AddComponent<SceneLoadingView>();
        view.visibility = root.GetComponent<CanvasGroup>();

        RectTransform background = CreateRect("Background", canvas.transform);
        Stretch(background);
        var backdrop = background.gameObject.AddComponent<Image>();
        backdrop.color = theme != null ? theme.Ink : new Color32(10, 12, 22, 255);
        backdrop.raycastTarget = true;

        RectTransform safe = CreateRect("Safe area", canvas.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<ScreenSafeArea>();

        RectTransform heading = CreateRect("Loading label", safe);
        Center(heading, new Vector2(460f, 66f), new Vector2(0f, 30f));
        var label = heading.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = theme != null ? "Загрузка…" : "Loading…";
        label.fontSize = 42f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        theme?.ApplyText(label, GameUiStyleRole.Display);

        RectTransform track = CreateRect("Progress track", safe);
        Center(track, new Vector2(260f, 5f), new Vector2(0f, -23f));
        AddImage(track, theme != null ? theme.MutedSurface : new Color32(42, 48, 67, 255));
        view.progress = CreateRect("Loading progress", track);
        Stretch(view.progress);
        AddImage(view.progress, theme != null ? theme.Frame : new Color32(183, 199, 224, 255));

        return view;
    }

    internal void Begin(AsyncOperation loadingOperation)
    {
        operation = loadingOperation;
        visibility.alpha = 1f;
        visibility.blocksRaycasts = true;
        ShowProgress(operation.progress);

        eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            sendsNavigation = eventSystem.sendNavigationEvents;
            eventSystem.sendNavigationEvents = false;
        }
    }

    internal void Complete()
    {
        operation = null;
        ShowProgress(1f);
        visibility.blocksRaycasts = false;
        RestoreNavigation();
    }

    private void Update()
    {
        if (operation != null)
        {
            ShowProgress(operation.progress);
            return;
        }

        visibility.alpha = Mathf.MoveTowards(visibility.alpha, 0f, Time.unscaledDeltaTime / FadeSeconds);
        if (visibility.alpha == 0f)
            Destroy(gameObject);
    }

    private void OnDestroy() => RestoreNavigation();

    private void RestoreNavigation()
    {
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = sendsNavigation;
        eventSystem = null;
    }

    private void ShowProgress(float value) => progress.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Center(RectTransform rect, Vector2 size, Vector2 offset)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
    }

    private static void AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }
}
