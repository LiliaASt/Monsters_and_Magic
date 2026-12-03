using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(ProfileDisplayView))]
public class ProfileDisplayController : MonoBehaviour
{
    private ProfileDisplayView view;

    private void Awake()
    {
        view = GetComponent<ProfileDisplayView>();
    }

    private void OnEnable()
    {
        var player = GameContext.Instance.Player;

        view.SetName(player.Name);

        view.SetHeroLevel(player.SelectedHero.GlobalLevel);

        int crystals = player.Resources.Get("crystals");
        view.SetCrystals(crystals);

        view.SetStats(
            player.Stats.totalRuns,
            player.Stats.wins,
            player.Stats.deaths,
            player.Stats.totalKills
        );

        view.SetBackButtonClick(OnBackClicked);
    }

    private void OnBackClicked()
    {
        SceneManager.LoadScene("MainMenu");
    }
}