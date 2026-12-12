using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemySpriteAnimation : MonoBehaviour
{
    private enum Clip { Move, Windup, Release, Death }

    [SerializeField] private SpriteAnimationProfile animationProfile;
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [Tooltip("Optional local windup override for this prefab.")]
    [SerializeField] private Sprite[] windup = Array.Empty<Sprite>();
    [SerializeField, HideInInspector] private Sprite[] move = Array.Empty<Sprite>();
    [SerializeField, HideInInspector] private Sprite[] release = Array.Empty<Sprite>();
    [SerializeField, HideInInspector] private Sprite[] death = Array.Empty<Sprite>();

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Clip clip;
    private SpriteFrameCursor cursor;
    private Sprite[] moveFrames = Array.Empty<Sprite>();
    private Sprite[] windupFrames = Array.Empty<Sprite>();
    private Sprite[] releaseFrames = Array.Empty<Sprite>();
    private Sprite[] deathFrames = Array.Empty<Sprite>();

    internal bool IsRecovering => clip == Clip.Release && releaseFrames.Length > 0;
    internal IReadOnlyList<Sprite> DeathFrames => deathFrames;

    private float PlaybackRate => Mathf.Max(1f, framesPerSecond);

    internal void Bind(Rigidbody2D rigidbody, SpriteRenderer renderer)
    {
        body = rigidbody;
        sprite = renderer;
        moveFrames = animationProfile != null ? animationProfile.MoveFrames : move;
        releaseFrames = animationProfile != null ? animationProfile.ReleaseFrames : release;
        deathFrames = animationProfile != null ? animationProfile.DeathFrames : death;
        windupFrames = animationProfile != null && windup.Length == 0 ? animationProfile.WindupFrames : windup;
        cursor.Seek(UnityEngine.Random.value * moveFrames.Length);
    }

    internal void StartAttack() => Play(Clip.Windup);

    internal void ReleaseAttack()
    {
        if (clip == Clip.Windup)
            Play(Clip.Release);
    }

    internal void CancelAttack()
    {
        if (clip == Clip.Windup || clip == Clip.Release)
            Play(Clip.Move);
    }

    internal float PlayDeath()
    {
        Play(Clip.Death);
        return deathFrames.Length / PlaybackRate;
    }

    private void Update()
    {
        if (sprite == null)
            return;

        if (clip != Clip.Move || body.linearVelocity.sqrMagnitude >= .01f)
            cursor.Advance(Time.deltaTime, PlaybackRate);

        if (IsRecovering && cursor.Frame >= releaseFrames.Length)
            Play(Clip.Move);
        else
            ShowFrame();
    }

    private void Play(Clip value)
    {
        clip = value;
        cursor.Seek();
        ShowFrame();
    }

    private void ShowFrame()
    {
        Sprite[] frames = clip switch
        {
            Clip.Windup => windupFrames,
            Clip.Release => releaseFrames,
            Clip.Death => deathFrames,
            _ => moveFrames
        };
        if (sprite == null || frames.Length == 0)
            return;

        sprite.sprite = frames[cursor.GetFrame(frames.Length, loop: clip == Clip.Move)];
    }
}
