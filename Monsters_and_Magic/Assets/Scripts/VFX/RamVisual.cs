using UnityEngine;
using UnityEngine.Rendering;

internal sealed class RamVisual
{
    private const float PulseDuration = .18f;
    private static readonly int TintColor = Shader.PropertyToID("_TintColor");
    private static readonly Vector3 LeftTrailOffset = new(-.24f, .29f, -.035f);
    private static readonly Vector3 RightTrailOffset = new(-.31f, -.26f, -.035f);

    private readonly Material accelerationMaterial;
    private readonly MaterialPropertyBlock pulseProperties = new();
    private GameObject acceleration;
    private TrailRenderer leftTrail;
    private TrailRenderer rightTrail;
    private MeshRenderer pulse;
    private Vector3 pulseOrigin;
    private float pulseStarted;

    public RamVisual(Material accelerationMaterial)
    {
        this.accelerationMaterial = accelerationMaterial;
    }

    public void ShowRush(Transform caster, Vector2 direction)
    {
        if (accelerationMaterial == null || caster == null)
            return;

        if (acceleration == null)
            BuildAcceleration(caster);

        if (!acceleration.activeSelf)
            StartAcceleration(caster, direction);

        UpdatePulse();
    }

    public void Dispose()
    {
        HideAcceleration();
        if (acceleration != null)
            Object.Destroy(acceleration);
        acceleration = null;
    }

    private void BuildAcceleration(Transform caster)
    {
        acceleration = new GameObject("Ram acceleration");
        acceleration.SetActive(false);
        acceleration.transform.SetParent(caster, false);

        SpriteRenderer sprite = ActorVisual.FindSprite(caster);
        string sortingLayer = sprite != null ? sprite.sortingLayerName : "VFX";
        int sortingOrder = sprite != null ? sprite.sortingOrder - 2 : 8;
        leftTrail = CreateTrail(LeftTrailOffset, .13f, .20f, sortingLayer, sortingOrder);
        rightTrail = CreateTrail(RightTrailOffset, .10f, .16f, sortingLayer, sortingOrder);

        var flash = new GameObject("Ram launch pulse");
        flash.transform.SetParent(acceleration.transform, false);
        pulse = VfxMesh.Mount(flash, VfxMesh.UnitQuad, accelerationMaterial, sortingOrder + 1, sortingLayer);
    }

    private TrailRenderer CreateTrail(Vector3 offset, float width, float lifetime, string sortingLayer, int sortingOrder)
    {
        var streak = new GameObject("Ram speed ribbon");
        streak.transform.SetParent(acceleration.transform, false);
        streak.transform.localPosition = offset;

        var trail = streak.AddComponent<TrailRenderer>();
        trail.sharedMaterial = accelerationMaterial;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.sortingLayerName = sortingLayer;
        trail.sortingOrder = sortingOrder;
        trail.time = lifetime;
        trail.minVertexDistance = .04f;
        trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, 0f);
        trail.startColor = new Color(1f, .76f, .40f, .88f);
        trail.endColor = new Color(1f, .35f, .15f, 0f);
        var properties = new MaterialPropertyBlock();
        properties.SetColor(TintColor, new Color(2.4f, 1.8f, .85f));
        trail.SetPropertyBlock(properties);
        return trail;
    }

    private void StartAcceleration(Transform caster, Vector2 direction)
    {
        float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        acceleration.transform.rotation = Quaternion.Euler(0f, 0f, heading);
        pulseOrigin = caster.position - (Vector3)direction * .29f + Vector3.back * .03f;
        pulseStarted = Time.time;
        acceleration.SetActive(true);
        leftTrail.Clear();
        rightTrail.Clear();
        pulse.enabled = true;
    }

    private void UpdatePulse()
    {
        if (!pulse.enabled)
            return;

        float progress = Mathf.Clamp01((Time.time - pulseStarted) / PulseDuration);
        if (progress >= 1f)
        {
            pulse.enabled = false;
            return;
        }

        pulse.transform.position = pulseOrigin;
        pulse.transform.localScale = new Vector3(Mathf.Lerp(.48f, 1.37f, progress),
            Mathf.Lerp(.25f, .67f, progress), 1f);
        float fade = 1f - progress;
        pulseProperties.SetColor(TintColor, new Color(2.2f, 1.16f, .48f, .90f * fade * fade));
        pulse.SetPropertyBlock(pulseProperties);
    }

    private void HideAcceleration()
    {
        if (acceleration != null)
            acceleration.SetActive(false);
    }
}
