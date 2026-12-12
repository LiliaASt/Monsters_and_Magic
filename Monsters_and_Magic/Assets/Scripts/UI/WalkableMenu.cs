using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class WalkableMenu : MonoBehaviour
{
    public enum Destination { Shop, Profile, Battle, Tavern }

    [Serializable]
    public struct Station
    {
        public Transform location;
        public Destination destination;
        [Min(.05f)] public float radius;
    }

    [Serializable]
    public sealed class BackdropLayer
    {
        public SpriteRenderer art;
        [Range(0f, 1f)] public float travel;

        private Vector3 origin;
        private Vector3 scale;
        private float width;

        public void Capture()
        {
            origin = art.transform.position;
            scale = art.transform.localScale;
            width = art.bounds.size.x;
        }

        public void Follow(float cameraOffset, float halfSpan, float halfScreen, float floor)
        {
            float cover = Mathf.Max(1f, 2f * (halfScreen + halfSpan * travel + .25f) / width);
            Vector3 position = origin;
            position.x += cameraOffset * (1f - travel);
            position.y = floor + (origin.y - floor) * cover;
            art.transform.position = position;
            art.transform.localScale = scale * cover;
        }
    }

    [SerializeField] private MainMenuController navigation;
    [SerializeField] private Rigidbody2D avatar;
    [SerializeField] private HeroAnimationPresenter animationPresenter;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private BackdropLayer[] backgroundLayers;
    [SerializeField] private Station[] stations;
    [SerializeField] private CanvasGroup directions;
    [SerializeField] private Vector2 walkingBounds = new(-11.25f, 8.15f);
    [SerializeField, Min(.1f)] private float speed = 4.6f;
    [SerializeField, Min(.05f)] private float visitDelay = .32f;

    private float input;
    private float cameraVelocity;
    private float? restoredAvatarX;
    private float floorY;
    private bool walked;
    private float visitTime;
    private int nearbyStation = -1;
    private int blockedStation = -1;
    private bool transitioning;

    private void Start()
    {
        GameContext context = GameContext.Instance;
        animationPresenter.Bind(context.Player.SelectedHero);
        floorY = avatar.position.y;
        Vector3 cameraPosition = viewCamera.transform.position;
        cameraPosition.x = avatar.position.x;
        if (context.Flow.TryTakeHubReturnState(out GameFlowService.HubReturnState hubState))
        {
            float x = Mathf.Clamp(hubState.AvatarX, walkingBounds.x, walkingBounds.y);
            Vector3 avatarPosition = avatar.transform.position;
            avatarPosition.x = x;
            avatar.transform.position = avatarPosition;
            avatar.position = new Vector2(x, floorY);
            avatar.linearVelocity = Vector2.zero;
            restoredAvatarX = x;
            cameraPosition = hubState.CameraPosition;
            blockedStation = FindStation(x);
            walked = true;
            directions.alpha = 0f;
        }

        viewCamera.transform.position = cameraPosition;

        foreach (BackdropLayer layer in backgroundLayers)
            layer.Capture();
        UpdateBackdrop();
    }

    private void Update()
    {
        if (transitioning)
            return;

        float deltaTime = Time.unscaledDeltaTime;
        input = ReadMoveInput();
        walked |= Mathf.Abs(avatar.position.x) > .85f;
        directions.alpha = Mathf.MoveTowards(directions.alpha, walked ? 0f : 1f, 3f * deltaTime);
        CheckStations(deltaTime);
    }

    private void FixedUpdate()
    {
        float desired = transitioning ? 0f : input * speed;
        float x = avatar.position.x;
        float next = Mathf.Clamp(x + desired * Time.fixedDeltaTime, walkingBounds.x, walkingBounds.y);
        avatar.linearVelocity = new Vector2((next - x) / Time.fixedDeltaTime, 0f);
    }

    private void LateUpdate()
    {
        if (!transitioning && (!restoredAvatarX.HasValue ||
            !Mathf.Approximately(avatar.position.x, restoredAvatarX.Value)))
        {
            restoredAvatarX = null;
            Vector3 position = viewCamera.transform.position;
            position.x = Mathf.SmoothDamp(position.x, avatar.transform.position.x, ref cameraVelocity,
                .19f, Mathf.Infinity, Time.unscaledDeltaTime);
            viewCamera.transform.position = position;
        }

        UpdateBackdrop();
    }

    private void UpdateBackdrop()
    {
        float center = (walkingBounds.x + walkingBounds.y) * .5f;
        float halfSpan = (walkingBounds.y - walkingBounds.x) * .5f;
        float halfScreen = viewCamera.orthographicSize * viewCamera.aspect;
        float cameraOffset = viewCamera.transform.position.x - center;
        foreach (BackdropLayer layer in backgroundLayers)
            layer.Follow(cameraOffset, halfSpan, halfScreen, floorY);
    }

    private void CheckStations(float seconds)
    {
        int current = FindStation(avatar.position.x);
        if (blockedStation >= 0)
        {
            if (current == blockedStation)
                return;
            blockedStation = -1;
        }

        if (current != nearbyStation || input != 0f)
            visitTime = 0f;

        nearbyStation = current;
        if (current < 0)
            return;

        Destination stationDestination = stations[current].destination;
        if (stationDestination != Destination.Battle)
        {
            if (input != 0f || Mathf.Abs(avatar.linearVelocity.x) > .1f)
                return;
            visitTime += seconds;
            if (visitTime < visitDelay)
                return;
        }

        transitioning = true;
        avatar.linearVelocity = Vector2.zero;
        OpenDestination(stationDestination);
    }

    private int FindStation(float x)
    {
        for (int i = 0; i < stations.Length; i++)
            if (Mathf.Abs(x - stations[i].location.position.x) <= stations[i].radius)
                return i;

        return -1;
    }

    private void OpenDestination(Destination destination)
    {
        var hubState = new GameFlowService.HubReturnState(avatar.position.x, viewCamera.transform.position);
        if (!navigation.OpenDestination(destination, hubState))
        {
            transitioning = false;
            blockedStation = FindStation(hubState.AvatarX);
        }
    }

    private static float ReadMoveInput()
    {
        if (Keyboard.current is Keyboard keyboard)
        {
            float left = keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed ? 1f : 0f;
            float right = keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed ? 1f : 0f;
            if (left != right)
                return right - left;
        }

        if (Touchscreen.current is Touchscreen touch && touch.primaryTouch.press.isPressed)
            return PointerDirection(touch.primaryTouch.position.ReadValue().x);

        if (Mouse.current is Mouse mouse && mouse.leftButton.isPressed)
            return PointerDirection(mouse.position.ReadValue().x);

        return 0f;
    }

    private static float PointerDirection(float x)
    {
        float horizontal = x / Mathf.Max(Screen.width, 1) - .5f;
        return Mathf.Abs(horizontal) >= .055f ? Mathf.Sign(horizontal) : 0f;
    }
}
