using System;
using System.Linq;
using UnityEngine;

public class GameContext : MonoBehaviour
{
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private string gameScene = "Game";
    [SerializeField] private GameUiTheme loadingTheme;

    public static GameContext Instance { get; private set; }

    public ProfileService Profile { get; private set; }
    public GameFlowService Flow { get; private set; }
    public RunCompletionService RunCompletion { get; private set; }
    public Player Player => Profile.Player;
    private ConnectivityService connectivity;
    private CloudSyncService cloudSync;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Profile = LoadProfile(GameCatalog.Load(), new JsonFileStorage<ProfileState>("profile.json"));

        Flow = new GameFlowService(
            Profile,
            menuScene,
            gameScene,
            loadingTheme);

        RunCompletion = new RunCompletionService(Profile);

        connectivity = gameObject.AddComponent<ConnectivityService>();
        cloudSync = gameObject.AddComponent<CloudSyncService>();
        cloudSync.Initialize(Profile, connectivity);
    }

    internal static ProfileService LoadProfile(GameCatalog catalog, ILocalStorage<ProfileState> storage)
    {
        if (catalog == null)
            throw new InvalidOperationException("The GameCatalog asset is missing from Resources.");

        var profiles = new ProfileService(storage, new ProfileFactory(catalog.StartingHeroes),
            catalog.heroes.ToDictionary(config => config.id), catalog.resources);
        profiles.Load();
        return profiles;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            Profile.Save();
    }

    private void OnApplicationQuit()
    {
        Profile.Save();
    }

    public void Save()
    {
        Profile.Save();
        cloudSync?.MarkDirty();
    }

    public void MarkProfileDirty()
    {
        cloudSync.MarkDirty();
    }
}
