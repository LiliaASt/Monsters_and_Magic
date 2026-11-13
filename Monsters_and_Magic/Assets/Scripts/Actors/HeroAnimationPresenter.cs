using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// Plays hero frames directly from a SpriteAtlas. A new visual only needs a
/// HeroConfig reference to an atlas with idle_N, run_N and cast_N sprites.
/// </summary>
public class HeroAnimationPresenter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private HeroActor actor;

    private Rigidbody2D body;
    private HeroActor boundActor;
    private Sprite[] idle = new Sprite[0];
    private Sprite[] run = new Sprite[0];
    private Sprite[] cast = new Sprite[0];
    private float idleFps = 4f;
    private float runFps = 10f;
    private float castFps = 6f;
    private float frameTimer;
    private int frameIndex;
    private float castTimer;
    private Sprite[] currentFrames;

    public void Bind(Hero hero)
    {
        if (boundActor != null)
            boundActor.Attacked -= HandleAttacked;

        actor ??= GetComponent<HeroActor>();
        sprite ??= transform.Find("Visual")?.GetComponent<SpriteRenderer>();

        if (actor == null || sprite == null)
            return;

        boundActor = actor;
        boundActor.Attacked += HandleAttacked;

        idle = LoadFrames(hero.SpriteAtlas, "idle");
        run = LoadFrames(hero.SpriteAtlas, "run");
        cast = LoadFrames(hero.SpriteAtlas, "cast");
        idleFps = hero.IdleFps;
        runFps = hero.RunFps;
        castFps = hero.CastFps;

        frameTimer = 0f;
        frameIndex = 0;
        castTimer = 0f;
        currentFrames = null;

        if (idle.Length > 0)
            sprite.sprite = idle[0];
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        actor ??= GetComponent<HeroActor>();
        sprite ??= transform.Find("Visual")?.GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (sprite == null)
            return;

        bool moving = body != null && body.linearVelocity.sqrMagnitude > 0.01f;

        if (castTimer > 0f)
        {
            castTimer -= Time.deltaTime;
            PlayFrames(cast, castFps, loop: false);
            return;
        }

        PlayFrames(moving ? run : idle, moving ? runFps : idleFps, loop: true);
    }

    private void OnDestroy()
    {
        if (boundActor != null)
            boundActor.Attacked -= HandleAttacked;
    }

    private static Sprite[] LoadFrames(SpriteAtlas atlas, string prefix)
    {
        if (atlas == null)
            return new Sprite[0];

        var frames = new List<Sprite>();

        for (int index = 0; index < 128; index++)
        {
            Sprite frame = atlas.GetSprite(prefix + "_" + index);

            if (frame == null)
                break;

            frames.Add(frame);
        }

        if (frames.Count == 0)
            Debug.LogWarning("[HeroAnim] atlas has no " + prefix + "_N sprites.");

        return frames.ToArray();
    }

    private void PlayFrames(Sprite[] frames, float fps, bool loop)
    {
        if (frames.Length == 0)
            return;

        if (!ReferenceEquals(frames, currentFrames))
        {
            currentFrames = frames;
            frameIndex = 0;
            frameTimer = 0f;
        }

        frameTimer += Time.deltaTime;

        while (frameTimer >= 1f / fps)
        {
            frameTimer -= 1f / fps;
            frameIndex++;

            if (frameIndex >= frames.Length)
                frameIndex = loop ? 0 : frames.Length - 1;
        }

        sprite.sprite = frames[frameIndex];
    }

    private void HandleAttacked()
    {
        if (cast.Length > 0)
        {
            castTimer = cast.Length / castFps;
            currentFrames = null;
            frameIndex = 0;
            frameTimer = 0f;
        }
    }
}
