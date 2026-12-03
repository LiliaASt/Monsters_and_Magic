using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(EndScreenView))]
public class EndScreenController : MonoBehaviour
{
    private EndScreenView view;

    private void Awake()
    {
        view = GetComponent<EndScreenView>();
    }

    private void OnEnable()
    {
        RunCompletion completion = FindFirstObjectByType<RunManager>().Completion;
        view.Show(completion);
    }

    public void OnReturnToMenuClicked()
    {
        GameContext.Instance.Flow.OpenMenu();
    }

    public void OnRetryClicked()
    {
        SceneManager.LoadScene("Game");
    }
}
