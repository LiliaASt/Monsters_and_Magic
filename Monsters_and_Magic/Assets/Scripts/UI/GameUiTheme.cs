using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum GameUiStyleRole
{
    Body,
    Display,
    Accent,
    PrimaryButton,
    SecondaryButton,
    Panel,
    Frame,
    Dimmer,
    MutedSurface
}

[CreateAssetMenu(menuName = "UI/Game UI Theme")]
public sealed class GameUiTheme : ScriptableObject
{
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material bodyMaterial;
    [SerializeField] private Material displayMaterial;
    [SerializeField] private Material accentMaterial;

    [SerializeField] private Color textTop = new Color32(248, 249, 255, 255);
    [SerializeField] private Color textBottom = new Color32(183, 199, 224, 255);
    [SerializeField] private Color ink = new Color32(10, 12, 22, 255);
    [SerializeField] private Color primary = new Color32(69, 90, 133, 255);
    [SerializeField] private Color secondary = new Color32(47, 56, 76, 255);
    [SerializeField] private Color panel = new Color32(28, 33, 48, 255);
    [SerializeField] private Color frame = new Color32(141, 160, 191, 255);
    [SerializeField] private Color dimmer = new Color32(12, 14, 24, 178);
    [SerializeField] private Color mutedSurface = new Color32(42, 48, 67, 255);

    public TMP_FontAsset Font => font;
    public Material BodyMaterial => bodyMaterial;
    public Material DisplayMaterial => displayMaterial;
    public Material AccentMaterial => accentMaterial;
    public Color TextTop => textTop;
    public Color TextBottom => textBottom;
    public Color Ink => ink;
    public Color Primary => primary;
    public Color Secondary => secondary;
    public Color Panel => panel;
    public Color Frame => frame;
    public Color Dimmer => dimmer;
    public Color MutedSurface => mutedSurface;

    public void ApplyText(TMP_Text text, GameUiStyleRole role = GameUiStyleRole.Body)
    {
        if (text == null)
            return;

        if (font != null)
            text.font = font;

        Material material = role switch
        {
            GameUiStyleRole.Display => displayMaterial,
            GameUiStyleRole.Accent => accentMaterial,
            _ => bodyMaterial
        };
        if (material == null)
            material = bodyMaterial;
        if (material != null)
            text.fontSharedMaterial = material;

        text.color = new Color(1f, 1f, 1f, text.color.a);
        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(textTop, textTop, textBottom, textBottom);
    }

    public void ApplyButton(Button button, bool primary)
    {
        if (button != null)
            ApplyGraphic(button.targetGraphic, primary ? GameUiStyleRole.PrimaryButton : GameUiStyleRole.SecondaryButton);
    }

    public void ApplyGraphic(Graphic graphic, GameUiStyleRole role)
    {
        if (graphic == null)
            return;

        graphic.color = role switch
        {
            GameUiStyleRole.PrimaryButton => primary,
            GameUiStyleRole.SecondaryButton => secondary,
            GameUiStyleRole.Panel => panel,
            GameUiStyleRole.Frame => frame,
            GameUiStyleRole.Dimmer => dimmer,
            GameUiStyleRole.MutedSurface => mutedSurface,
            _ => graphic.color
        };
    }
}
