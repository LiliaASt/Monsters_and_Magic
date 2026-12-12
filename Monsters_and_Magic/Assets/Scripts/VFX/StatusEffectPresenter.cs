using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StatusEffectPresenter : MonoBehaviour
{
    private readonly List<(ActiveStatusEffect Effect, GameObject Root)> visuals = new();
    private IDamageable owner;
    private SpriteRenderer sprite;
    private Health health;
    private Transform bodyAnchor;
    private Transform feetAnchor;

    private void Awake()
    {
        owner = GetComponent<IDamageable>();
        sprite = ActorVisual.FindSprite(transform);
    }

    private void LateUpdate()
    {
        Health current = owner?.Health;
        if (current != health)
            Bind(current);

        if (bodyAnchor != null)
            PositionBodyAnchor();
    }

    private void OnDisable()
    {
        Bind(null);
    }

    private void Bind(Health current)
    {
        if (health != null)
        {
            health.Statuses.Changed -= Refresh;
            health.Statuses.StunTriggered -= PlayStun;
        }

        RemoveAnchors();
        health = current;
        if (health == null)
            return;

        health.Statuses.Changed += Refresh;
        health.Statuses.StunTriggered += PlayStun;
        Refresh();
    }

    private void Refresh()
    {
        IReadOnlyList<ActiveStatusEffect> active = health.Statuses.Active;
        if (active.Count == 0)
        {
            RemoveAnchors();
            return;
        }

        for (int i = visuals.Count - 1; i >= 0; i--)
        {
            if (Contains(active, visuals[i].Effect))
                continue;

            visuals[i].Root.SetActive(false);
            Destroy(visuals[i].Root);
            visuals.RemoveAt(i);
        }

        foreach (ActiveStatusEffect effect in active)
        {
            StatusEffectConfig config = effect.Config;
            if ((config.activeVfx == null && config.stunVfx == null) || FindVisual(effect) != null)
                continue;

            var root = new GameObject(config.displayName);
            root.transform.SetParent(GetAnchor(config.vfxAttachment), false);
            if (config.activeVfx != null)
                VfxEffect.Attach(config.activeVfx, root.transform);
            visuals.Add((effect, root));
        }

        if (visuals.Count == 0)
            RemoveAnchors();
    }

    private void PlayStun(ActiveStatusEffect effect)
    {
        GameObject pulse = effect.Config.stunVfx;
        GameObject root = FindVisual(effect);
        if (root != null && pulse != null)
            VfxEffect.Attach(pulse, root.transform);
    }

    private GameObject FindVisual(ActiveStatusEffect effect)
    {
        foreach (var visual in visuals)
            if (visual.Effect == effect)
                return visual.Root;
        return null;
    }

    private static bool Contains(IReadOnlyList<ActiveStatusEffect> effects, ActiveStatusEffect target)
    {
        foreach (ActiveStatusEffect effect in effects)
            if (effect == target)
                return true;
        return false;
    }

    private Transform GetAnchor(StatusVfxAttachment attachment)
    {
        if (attachment == StatusVfxAttachment.Feet)
            return feetAnchor ??= CreateAnchor("Status effects at feet");

        if (bodyAnchor == null)
        {
            bodyAnchor = CreateAnchor("Status effects");
            PositionBodyAnchor();
        }
        return bodyAnchor;
    }

    private Transform CreateAnchor(string anchorName)
    {
        var anchor = new GameObject(anchorName).transform;
        anchor.SetParent(transform, false);
        return anchor;
    }

    private void PositionBodyAnchor()
    {
        if (sprite == null)
            return;

        Bounds bounds = sprite.bounds;
        bodyAnchor.SetPositionAndRotation(bounds.center, sprite.transform.rotation);
        bodyAnchor.localScale = Vector3.one * Mathf.Clamp(bounds.size.y, .65f, 2.4f);
    }

    private void RemoveAnchors()
    {
        RemoveAnchor(ref bodyAnchor);
        RemoveAnchor(ref feetAnchor);
        visuals.Clear();
    }

    private static void RemoveAnchor(ref Transform anchor)
    {
        if (anchor != null)
        {
            anchor.gameObject.SetActive(false);
            Destroy(anchor.gameObject);
            anchor = null;
        }
    }
}
