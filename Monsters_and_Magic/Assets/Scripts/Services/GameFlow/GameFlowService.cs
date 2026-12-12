using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowService
{
    public readonly struct HubReturnState
    {
        public readonly float AvatarX;
        public readonly Vector3 CameraPosition;

        public HubReturnState(float avatarX, Vector3 cameraPosition)
        {
            AvatarX = avatarX;
            CameraPosition = cameraPosition;
        }
    }

    private enum Screen { Hub, Shop, Profile, Tavern, Battle }

    private const string ShopScene = "Shop";
    private const string ProfileScene = "Profile";
    private const string TavernScene = "Tavern";
    private readonly ProfileService profile;
    private readonly string menuScene;
    private readonly string gameScene;
    private readonly GameUiTheme loadingTheme;

    private Screen? loadingScreen;
    private HubReturnState? hubReturnState;
    private SceneLoadingView loadingView;

    internal bool IsLoading => loadingScreen.HasValue;

    public GameFlowService(
        ProfileService profile,
        string menuScene,
        string gameScene,
        GameUiTheme loadingTheme = null)
    {
        this.profile = profile;
        this.menuScene = menuScene;
        this.gameScene = gameScene;
        this.loadingTheme = loadingTheme;
    }

    public bool StartGame(HubReturnState? hubState = null)
    {
        return Load(Screen.Battle, hubState);
    }

    public bool RetryBattle()
    {
        return Load(Screen.Battle, keepPausedUntilLoaded: true, retryBattle: true);
    }

    public bool OpenMenu(bool keepPausedUntilLoaded = false)
    {
        return Load(Screen.Hub, keepPausedUntilLoaded: keepPausedUntilLoaded);
    }

    public bool OpenShop(HubReturnState? hubState = null)
    {
        return Load(Screen.Shop, hubState);
    }

    public bool OpenProfile(HubReturnState? hubState = null)
    {
        return Load(Screen.Profile, hubState);
    }

    public bool OpenTavern(HubReturnState hubState)
    {
        return Load(Screen.Tavern, hubState);
    }

    public bool TryTakeHubReturnState(out HubReturnState hubState)
    {
        hubState = default;
        if (SceneManager.GetActiveScene().name != menuScene || !hubReturnState.HasValue ||
            (loadingScreen.HasValue && loadingScreen != Screen.Hub))
            return false;

        hubState = hubReturnState.Value;
        hubReturnState = null;
        return true;
    }

    public void Quit()
    {
        profile.Save();
        Application.Quit();
    }

    private bool Load(Screen next, HubReturnState? hubState = null,
        bool keepPausedUntilLoaded = false, bool retryBattle = false)
    {
        Screen current = ActiveScreen();
        bool canLoad = retryBattle
            ? current == Screen.Battle && next == Screen.Battle
            : current != next && (current == Screen.Hub || next == Screen.Hub);
        if (loadingScreen.HasValue || !canLoad)
            return false;

        if (current == Screen.Battle || next == Screen.Battle)
            profile.Save();

        AsyncOperation operation = SceneManager.LoadSceneAsync(SceneName(next), LoadSceneMode.Single);
        if (operation == null)
            return false;

        loadingScreen = next;
        if (current == Screen.Hub)
            hubReturnState = hubState;

        if (loadingView == null)
            loadingView = SceneLoadingView.Create(loadingTheme);
        loadingView.Begin(operation);

        if (!keepPausedUntilLoaded)
            Time.timeScale = 1f;

        operation.completed += _ =>
        {
            if (keepPausedUntilLoaded)
                Time.timeScale = 1f;
            loadingScreen = null;
            if (loadingView != null)
                loadingView.Complete();
        };

        return true;
    }

    private Screen ActiveScreen()
    {
        return SceneManager.GetActiveScene().name switch
        {
            ShopScene => Screen.Shop,
            ProfileScene => Screen.Profile,
            TavernScene => Screen.Tavern,
            var name when name == gameScene => Screen.Battle,
            _ => Screen.Hub,
        };
    }

    private string SceneName(Screen screen)
    {
        return screen switch
        {
            Screen.Shop => ShopScene,
            Screen.Profile => ProfileScene,
            Screen.Tavern => TavernScene,
            Screen.Battle => gameScene,
            _ => menuScene,
        };
    }
}
