using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

[CreateAssetMenu(fileName = "SpriteAnimationProfile", menuName = "Monsters and Magic/Sprite Animation Profile")]
public sealed class SpriteAnimationProfile : ScriptableObject
{
    [Tooltip("Default named frames are read from this atlas. Explicit clips can also be assigned below.")]
    public SpriteAtlas atlas;
    public Sprite[] idle = Array.Empty<Sprite>();
    public Sprite[] move = Array.Empty<Sprite>();
    public Sprite[] windup = Array.Empty<Sprite>();
    public Sprite[] release = Array.Empty<Sprite>();
    public Sprite[] death = Array.Empty<Sprite>();

    [Header("Hero playback")]
    [Min(.1f)] public float idleFps = 4f;
    [Min(.1f)] public float runFps = 10f;
    [Min(.1f)] public float castFps = 6f;
    [Min(.1f)] public float deathFps = 18f;
    [Tooltip("Zero-based cast frame that releases a spell. Use -1 for immediate attacks.")]
    [Min(-1)] public int spellReleaseFrame = -1;
    [Tooltip("Release point relative to the facing-right sprite pivot.")]
    public Vector2 spellReleaseOffset;
    [Tooltip("Waist positions for the run_lower_N frames, relative to their pivots.")]
    public Vector2[] runningCastWaists = Array.Empty<Vector2>();
    [Tooltip("Release point relative to the cast_upper_N frame's waist pivot.")]
    public Vector2 runningSpellReleaseOffset;

    internal Sprite[] IdleFrames => Resolve(idle, "idle");
    internal Sprite[] MoveFrames => Resolve(move, "run");
    internal Sprite[] WindupFrames => Resolve(windup, "windup", optional: true);
    internal Sprite[] ReleaseFrames => Resolve(release, "cast");
    internal Sprite[] DeathFrames => Resolve(death, "death", optional: true);

    private Sprite[] Resolve(Sprite[] frames, string prefix, bool optional = false) =>
        frames is { Length: > 0 } ? frames : LoadFrames(atlas, prefix, optional);

    internal static Sprite[] LoadFrames(SpriteAtlas atlas, string prefix, bool optional = false)
    {
        if (atlas == null)
            return Array.Empty<Sprite>();

        var frames = new List<Sprite>();
        for (int index = 0; index < 128; index++)
        {
            Sprite frame = atlas.GetSprite(prefix + "_" + index);
            if (frame == null)
                break;

            frames.Add(frame);
        }

        if (frames.Count == 0 && !optional)
            Debug.LogWarning("[SpriteAnimation] atlas has no " + prefix + "_N sprites.");

        return frames.ToArray();
    }
}
