using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GameUiStyledElement : MonoBehaviour
{
    [SerializeField] private GameUiTheme theme;
    [SerializeField] private GameUiStyleRole role;

    public GameUiTheme Theme => theme;
    public GameUiStyleRole Role => role;

    private void Awake()
    {
        Apply();
    }

    public void Configure(GameUiTheme value, GameUiStyleRole style)
    {
        theme = value;
        SetRole(style);
    }

    public void SetRole(GameUiStyleRole styleRole)
    {
        role = styleRole;
        Apply();
    }

    public void Apply()
    {
        if (theme == null)
            return;

        switch (role)
        {
            case GameUiStyleRole.Body:
            case GameUiStyleRole.Display:
            case GameUiStyleRole.Accent:
                theme.ApplyText(GetComponent<TMP_Text>(), role);
                break;

            case GameUiStyleRole.PrimaryButton:
            case GameUiStyleRole.SecondaryButton:
                if (TryGetComponent(out Button button))
                    theme.ApplyButton(button, role == GameUiStyleRole.PrimaryButton);
                else
                    theme.ApplyGraphic(GetComponent<Graphic>(), role);
                break;

            default:
                theme.ApplyGraphic(GetComponent<Graphic>(), role);
                break;
        }
    }
}
