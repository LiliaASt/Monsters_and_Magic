using UnityEngine;

public class HeroAnimationPresenter : MonoBehaviour, ICastPresentation
{
    private static readonly int MaterialTint = Shader.PropertyToID("_Color");

    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private HeroActor actor;

    private Rigidbody2D body;
    private Sprite[] idle = new Sprite[0];
    private Sprite[] run = new Sprite[0];
    private Sprite[] cast = new Sprite[0];
    private Sprite[] death = new Sprite[0];
    private Sprite[] runLower;
    private Sprite[] runUpper;
    private Sprite[] castUpper;
    private Vector2[] runningCastWaists;
    private Vector2 runningSpellReleaseOffset;
    private bool canLayerRun;
    private bool canLayerCast;
    private float idleFps = 4f;
    private float runFps = 10f;
    private float castFps = 6f;
    private float castPlaybackFps = 6f;
    private float deathFps;
    private SpriteFrameCursor pose;
    private SpriteFrameCursor stride;
    private float castTimer;
    private Sprite[] currentFrames;
    private bool showingHitProtection;
    private float opacityBeforeHit;
    private int spellReleaseFrame = -1;
    private Vector2 spellReleaseOffset;
    private SpriteRenderer upperBody;
    private Material defaultSpriteMaterial;
    private MaterialPropertyBlock materialProperties;

    private bool IsMoving => body != null && body.linearVelocity.sqrMagnitude > .01f;
    private bool IsLocomotionRequested => actor != null ? actor.IsLocomotionRequested : IsMoving;
    private bool HasUpperBody => upperBody != null && upperBody.enabled;
    private bool HasSpellRelease => sprite != null && spellReleaseFrame >= 0 && spellReleaseFrame < cast.Length;
    private bool HasIndependentGait => run.Length > 0 && (canLayerRun || HasSpellRelease);
    float ICastPresentation.GetReleaseDelay(float cooldown) => HasSpellRelease ? spellReleaseFrame / CastFpsFor(cooldown) : 0f;

    public void Bind(Hero hero)
    {
        actor ??= GetComponent<HeroActor>();
        sprite ??= ActorVisual.FindSprite(transform);

        if (sprite == null)
            return;

        EndLayeredPose();

        var profile = hero.Config.animationProfile;
        var atlas = hero.SpriteAtlas;
        idle = profile != null ? profile.IdleFrames : SpriteAnimationProfile.LoadFrames(atlas, "idle");
        run = profile != null ? profile.MoveFrames : SpriteAnimationProfile.LoadFrames(atlas, "run");
        cast = profile != null ? profile.ReleaseFrames : SpriteAnimationProfile.LoadFrames(atlas, "cast");
        death = profile != null ? profile.DeathFrames : SpriteAnimationProfile.LoadFrames(atlas, "death", optional: true);
        runLower = SpriteAnimationProfile.LoadFrames(atlas, "run_lower", optional: true);
        runUpper = SpriteAnimationProfile.LoadFrames(atlas, "run_upper", optional: true);
        castUpper = SpriteAnimationProfile.LoadFrames(atlas, "cast_upper", optional: true);
        runningCastWaists = profile != null ? profile.runningCastWaists : hero.Config.runningCastWaists;
        runningSpellReleaseOffset = profile != null ? profile.runningSpellReleaseOffset : hero.Config.runningSpellReleaseOffset;
        canLayerRun = run.Length > 0 && runLower.Length == run.Length && runUpper.Length == run.Length;
        canLayerCast = canLayerRun && castUpper.Length == cast.Length && runningCastWaists?.Length == run.Length;
        idleFps = Mathf.Max(.1f, hero.IdleFps);
        runFps = Mathf.Max(.1f, hero.RunFps);
        castFps = Mathf.Max(.1f, hero.CastFps);
        castPlaybackFps = castFps;
        deathFps = Mathf.Max(.1f, hero.DeathFps);
        spellReleaseFrame = profile != null ? profile.spellReleaseFrame : hero.Config.spellReleaseFrame;
        spellReleaseOffset = profile != null ? profile.spellReleaseOffset : hero.Config.spellReleaseOffset;
        defaultSpriteMaterial ??= sprite.sharedMaterial;
        sprite.sharedMaterial = hero.Config.spriteMaterial != null ? hero.Config.spriteMaterial : defaultSpriteMaterial;
        ApplyExposure(hero.Config.spriteExposure);

        pose.Seek();
        stride.Seek();
        castTimer = 0f;
        currentFrames = null;

        if (idle.Length > 0)
            sprite.sprite = idle[0];
    }

    public float PlayDeath()
    {
        if (sprite == null || death.Length == 0)
            return 0f;

        EndLayeredPose();
        UpdateHitProtectionFeedback();
        PlayFrames(death, deathFps, 0f, loop: false);
        return death.Length / deathFps;
    }

    Vector3 ICastPresentation.Release(Vector3 fallback)
    {
        if (!HasSpellRelease || ReferenceEquals(currentFrames, death))
            return fallback;

        if (!ReferenceEquals(currentFrames, cast) || pose.Frame < spellReleaseFrame)
        {
            currentFrames = cast;
            pose.Seek(spellReleaseFrame);
            castTimer = (cast.Length - spellReleaseFrame) / castPlaybackFps;
        }

        PresentCastPose();
        if (HasIndependentGait && IsLocomotionRequested)
        {
            if (!HasUpperBody || !canLayerCast)
                return fallback;

            return upperBody.transform.TransformPoint(MirrorOffset(runningSpellReleaseOffset, upperBody));
        }

        return sprite.transform.TransformPoint(MirrorOffset(spellReleaseOffset, sprite));
    }

    internal void CancelSpell()
    {
        if (ReferenceEquals(currentFrames, cast))
            castTimer = 0f;
    }

    public Bounds GetIdleVisualBounds()
    {
        var bounds = new Bounds();
        if (sprite == null)
            return bounds;

        bool hasVertex = false;
        Matrix4x4 toLocal = transform.worldToLocalMatrix * sprite.transform.localToWorldMatrix;
        foreach (Sprite frame in idle)
        {
            foreach (Vector2 vertex in frame.vertices)
            {
                Vector3 point = toLocal.MultiplyPoint3x4(vertex);
                if (!hasVertex)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    hasVertex = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        return bounds;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        actor ??= GetComponent<HeroActor>();
        sprite ??= ActorVisual.FindSprite(transform);
    }

    private void Update()
    {
        if (sprite == null)
            return;

        if (ReferenceEquals(currentFrames, death))
        {
            PlayFrames(death, deathFps, Time.unscaledDeltaTime, loop: false);
            return;
        }

        UpdateHitProtectionFeedback();
        bool moving = HasIndependentGait ? IsLocomotionRequested : IsMoving;
        if (HasIndependentGait)
        {
            if (moving)
            {
                stride.Advance(Time.deltaTime, runFps);
                stride.Wrap(run.Length);
            }
            else
                stride.Seek();
        }

        if (castTimer > 0f)
        {
            castTimer -= Time.deltaTime;
            PlayFrames(cast, castPlaybackFps, Time.deltaTime, loop: false);
            return;
        }

        if (moving && HasIndependentGait)
        {
            currentFrames = run;
            PresentRunningPose(casting: false);
            return;
        }

        EndLayeredPose();
        PlayFrames(moving ? run : idle, moving ? runFps : idleFps, Time.deltaTime, loop: true);
    }

    private void LateUpdate()
    {
        if (HasUpperBody)
            upperBody.sortingOrder = sprite.sortingOrder - 1;
    }

    private void ApplyExposure(float exposure)
    {
        if (exposure == 0f && materialProperties == null)
            return;

        Material material = sprite.sharedMaterial;
        if (material == null || !material.HasProperty(MaterialTint))
            return;

        materialProperties ??= new MaterialPropertyBlock();
        sprite.GetPropertyBlock(materialProperties);
        Vector4 tint = material.GetVector(MaterialTint);
        float gain = Mathf.Pow(2f, exposure);
        tint.x *= gain;
        tint.y *= gain;
        tint.z *= gain;
        materialProperties.SetVector(MaterialTint, tint);
        sprite.SetPropertyBlock(materialProperties);
    }

    private void PresentCastPose()
    {
        if (HasIndependentGait && IsLocomotionRequested)
        {
            PresentRunningPose(casting: true);
            return;
        }

        EndLayeredPose();
        sprite.sprite = cast[pose.GetFrame(cast.Length, loop: false)];
    }

    private void PresentRunningPose(bool casting)
    {
        int step = stride.Frame;
        if (!canLayerRun || !sprite.enabled)
        {
            EndLayeredPose();
            sprite.sprite = run[step];
            return;
        }

        if (sprite.sprite != runLower[step])
        {
            sprite.sprite = runLower[step];
            // Status icons and hit VFX are positioned using the full-body bounds.
            sprite.localBounds = run[step].bounds;
        }

        if (upperBody == null)
        {
            var upper = new GameObject("Cast Upper Body") { layer = sprite.gameObject.layer };
            upper.transform.SetParent(sprite.transform, false);
            upperBody = upper.AddComponent<SpriteRenderer>();
        }

        if (!upperBody.enabled || upperBody.sprite == null)
        {
            upperBody.sharedMaterial = sprite.sharedMaterial;
            upperBody.SetPropertyBlock(materialProperties);
            upperBody.maskInteraction = sprite.maskInteraction;
            upperBody.sortingLayerID = sprite.sortingLayerID;
        }

        bool overlayCast = casting && canLayerCast;
        upperBody.sprite = overlayCast ? castUpper[pose.GetFrame(cast.Length, loop: false)] : runUpper[step];
        upperBody.transform.localPosition = overlayCast ? MirrorOffset(runningCastWaists[step], sprite) : Vector2.zero;
        upperBody.flipX = sprite.flipX;
        upperBody.flipY = sprite.flipY;
        upperBody.color = sprite.color;
        upperBody.sortingOrder = sprite.sortingOrder - 1;
        upperBody.enabled = true;
    }

    private static Vector2 MirrorOffset(Vector2 offset, SpriteRenderer renderer)
    {
        return new Vector2(renderer.flipX ? -offset.x : offset.x, renderer.flipY ? -offset.y : offset.y);
    }

    private void EndLayeredPose()
    {
        if (!HasUpperBody)
            return;

        upperBody.enabled = false;
        upperBody.sprite = null;
        sprite.ResetLocalBounds();
    }

    private void OnDisable()
    {
        if (!HasUpperBody)
            return;

        EndLayeredPose();
        sprite.sprite = run[stride.Frame];
    }

    private void UpdateHitProtectionFeedback()
    {
        float remaining = actor?.Health?.HitProtectionRemaining ?? 0f;
        var color = sprite.color;
        if (remaining > 0f)
        {
            if (!showingHitProtection)
                opacityBeforeHit = color.a;

            showingHitProtection = true;
            color.a = opacityBeforeHit * (1f - .35f * Mathf.Abs(Mathf.Sin(remaining * 20f)));
            sprite.color = color;
        }
        else if (showingHitProtection)
        {
            showingHitProtection = false;
            color.a = opacityBeforeHit;
            sprite.color = color;
        }
    }

    private void PlayFrames(Sprite[] frames, float fps, float elapsed, bool loop)
    {
        if (frames.Length == 0)
            return;

        if (!ReferenceEquals(frames, currentFrames))
        {
            currentFrames = frames;
            pose.Seek();
        }

        pose.Advance(elapsed, fps);
        if (loop)
            pose.Wrap(frames.Length);

        if (ReferenceEquals(frames, cast))
            PresentCastPose();
        else
            sprite.sprite = frames[pose.GetFrame(frames.Length, loop)];
    }

    private float CastFpsFor(float cooldown) => Mathf.Max(castFps, cast.Length / Mathf.Max(Time.fixedDeltaTime, cooldown));

    internal void PlayAttack(float cooldown)
    {
        if (cast.Length == 0 || ReferenceEquals(currentFrames, death))
            return;

        castPlaybackFps = CastFpsFor(cooldown);
        castTimer = cast.Length / castPlaybackFps;
        currentFrames = null;
        PlayFrames(cast, castPlaybackFps, 0f, loop: false);
    }
}
