using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    private const float Lifetime = 0.64f;
    private const float Drift = 0.45f;

    private static readonly Color32 Light = new(250, 239, 218, 255);
    private static readonly Color32 Gold = new(255, 197, 110, 255);
    private static Material fallbackMaterial;

    [SerializeField] private TextMeshPro label;

    private float age;
    private Vector3 origin;
    private Vector3 up;

    public static DamagePopup Spawn(Vector3 position, float amount, DamagePopup prefab = null)
    {
        DamagePopup popup = prefab != null && prefab.label != null
            ? Instantiate(prefab)
            : CreateFallback();

        Camera camera = Camera.main;
        popup.up = camera != null ? camera.transform.up : Vector3.up;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        Quaternion rotation = camera != null ? camera.transform.rotation : Quaternion.identity;
        popup.origin = position + popup.up * 0.54f + right * Random.Range(-0.15f, 0.15f);
        popup.transform.SetPositionAndRotation(popup.origin, rotation);

        popup.label.SetText("{0}", Mathf.RoundToInt(amount));
        popup.label.color = amount >= 20f ? Gold : Light;
        popup.label.alpha = 0f;
        return popup;
    }

    private static DamagePopup CreateFallback()
    {
        GameObject popup = new("DamagePopup");
        DamagePopup component = popup.AddComponent<DamagePopup>();
        TextMeshPro text = popup.AddComponent<TextMeshPro>();
        component.label = text;

        text.fontSize = 4.2f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.renderer.sortingLayerName = "VFX";
        text.renderer.sortingOrder = 900;

        Material sourceMaterial = text.fontSharedMaterial;
        if (fallbackMaterial == null && sourceMaterial != null && sourceMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            fallbackMaterial = new Material(sourceMaterial);
            fallbackMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(22, 16, 23, 255));
            fallbackMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        }

        if (fallbackMaterial != null)
            text.fontSharedMaterial = fallbackMaterial;

        return component;
    }

    private void Update()
    {
        age += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(age / Lifetime);
        float eased = 1f - (1f - progress) * (1f - progress);
        transform.position = origin + up * (Drift * eased);

        float fadeIn = Mathf.Clamp01(age / 0.055f);
        float fadeOut = Mathf.Clamp01((Lifetime - age) / 0.23f);
        label.alpha = Mathf.Min(fadeIn, fadeOut);

        if (age >= Lifetime)
            Destroy(gameObject);
    }
}
