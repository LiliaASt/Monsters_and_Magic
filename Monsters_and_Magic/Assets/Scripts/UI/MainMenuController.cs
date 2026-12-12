using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI profileButtonText;
    [SerializeField] private Button shopButton; 

    private void Start()
    {
        if (shopButton != null)
        {
            shopButton.onClick.AddListener(OpenShop);
        }
    }

    public void OpenShop()
    {
        GameContext.Instance.Flow.OpenShop();
    }

    public void Play()
    {
        GameContext.Instance.Flow.StartGame();
    }

    public void OnStartGameClicked()
    {
        Play();
    }

    public void Exit()
    {
        GameContext.Instance.Flow.Quit();
    }

    public void OpenProfile()
    {
        GameContext.Instance.Flow.OpenProfile();
    }

    public bool OpenDestination(WalkableMenu.Destination destination, GameFlowService.HubReturnState hubState)
    {
        GameFlowService flow = GameContext.Instance.Flow;
        return destination switch
        {
            WalkableMenu.Destination.Shop => flow.OpenShop(hubState),
            WalkableMenu.Destination.Profile => flow.OpenProfile(hubState),
            WalkableMenu.Destination.Battle => flow.StartGame(hubState),
            WalkableMenu.Destination.Tavern => flow.OpenTavern(hubState),
            _ => false,
        };
    }
}
