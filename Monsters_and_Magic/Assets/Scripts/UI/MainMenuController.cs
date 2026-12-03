using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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
        SceneManager.LoadScene("Shop");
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
        SceneManager.LoadScene("Profile");
    }
}