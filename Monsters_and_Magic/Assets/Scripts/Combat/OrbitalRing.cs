using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(1)]
public sealed class OrbitalRing : MonoBehaviour
{
    private const float GuardSpinDuration = 2.4f;
    private readonly Dictionary<Health, double> nextHitAt = new();
    private readonly List<Health> expiredHits = new();
    private readonly List<(Transform Visual, Renderer[] Renderers)> blades = new();

    private IAttackSource caster;
    private Behaviour casterBehaviour;
    private Health casterHealth;
    private Rigidbody2D casterBody;
    private SpriteRenderer casterSprite;
    private YSort casterSort;
    private AttackInstance attack;
    private OrbitalAttackDefinition definition;
    private Camera gameplayCamera;
    private int talentRevision = -1;
    private float guardSpinBonus;
    private double angleAt;
    private double angleDegrees;
    private double nextCleanupAt;
    private double previousCheckAt = double.NegativeInfinity;
    private Vector2 previousCenter;
    private float previousRadius;
    private float previousAngle;

    internal void Initialize(IAttackSource source, AttackInstance instance, OrbitalAttackDefinition config)
    {
        caster = source;
        casterBehaviour = source as Behaviour;
        casterHealth = source.Health;
        casterBody = source.Origin.GetComponent<Rigidbody2D>();
        casterSprite = ActorVisual.FindSprite(source.Origin);
        casterSort = source.Origin.GetComponent<YSort>();
        attack = instance;
        definition = config;
        angleAt = Time.timeAsDouble;

        casterHealth.Died += Remove;
        LateUpdate();
    }

    private bool IsCasterActive => casterHealth != null && !casterHealth.IsDead &&
        (caster is not Behaviour || casterBehaviour != null && casterBehaviour.isActiveAndEnabled);

    private void FixedUpdate()
    {
        if (attack == null)
            return;

        RefreshTalents();
        double now = Time.fixedTimeAsDouble;
        angleDegrees = GetAngleDegrees(now);
        angleAt = Math.Max(angleAt, now);
        if (!IsCasterActive || casterHealth.Statuses.IsStunned)
        {
            previousCheckAt = double.NegativeInfinity;
            return;
        }

        AttackStats stats = attack.Stats;
        float radius = definition.GetRadius(attack);
        if (!(stats.damage > 0f) || !(radius > 0f) || !float.IsFinite(radius) ||
            !(definition.ContactRadius > 0f) || !float.IsFinite(definition.ContactRadius))
        {
            previousCheckAt = double.NegativeInfinity;
            return;
        }

        RemoveExpiredHits(now);
        float angle = (float)angleDegrees * Mathf.Deg2Rad;
        float halfSpan = float.IsFinite(definition.ContactSpan) ? Mathf.Max(0f, definition.ContactSpan * .5f) : 0f;
        Vector2 center = casterBody != null ? casterBody.position : (Vector2)transform.position;
        float bodySpeed = casterBody != null ? casterBody.linearVelocity.magnitude : 0f;
        float maxContinuousTravel = Mathf.Max(definition.ContactRadius, bodySpeed * Time.fixedDeltaTime * 2f);
        // A change in the orbit, a teleport or a gap in updates starts a fresh sweep.
        bool sweep = now - previousCheckAt <= Time.fixedDeltaTime * 1.5f && previousRadius == radius &&
            (center - previousCenter).sqrMagnitude <= maxContinuousTravel * maxContinuousTravel;
        AttackImpact impact = attack.Impact;

        for (int i = 0; i < blades.Count; i++)
        {
            if (!IsCasterActive || Time.timeScale <= 0f)
                return;

            Vector2 direction = DirectionOnOrbit(angle, i);
            Vector2 point = center + direction * radius;
            if (halfSpan > 0f)
            {
                Vector2 span = new Vector2(-direction.y, direction.x) * halfSpan;
                DamageAlong(point - span, point + span, stats, impact, now);
            }

            if (sweep || halfSpan <= 0f)
            {
                Vector2 lastPoint = sweep ? previousCenter + DirectionOnOrbit(previousAngle, i) * radius : point;
                DamageAlong(lastPoint, point, stats, impact, now);
            }
        }

        previousCenter = center;
        previousRadius = radius;
        previousCheckAt = now;
        previousAngle = angle;
    }

    private void DamageAlong(Vector2 from, Vector2 to, AttackStats stats, AttackImpact impact, double now)
    {
        foreach (var target in CombatTargets.AlongSegment(from, to, definition.ContactRadius, caster.Team))
        {
            if (!IsCasterActive || Time.timeScale <= 0f)
                return;

            Health health = target.Health;
            if (health == casterHealth || nextHitAt.TryGetValue(health, out double readyAt) && now < readyAt)
                continue;

            // Reserve the interval before damage events can change the run state.
            float interval = float.IsFinite(stats.cooldown) ? stats.cooldown : 0f;
            nextHitAt[health] = now + Mathf.Max(Time.fixedDeltaTime, interval);
            impact.Apply(health, stats.damage);
        }
    }

    private void LateUpdate()
    {
        if (attack == null)
            return;

        RefreshTalents();
        float radius = definition.GetRadius(attack);
        bool canShow = IsCasterActive && float.IsFinite(radius) && radius > 0f;
        Vector3 center = transform.position;
        Vector2 front = ForegroundDirection();
        float angle = (float)GetAngleDegrees(Time.timeAsDouble) * Mathf.Deg2Rad;
        int sortingLayer = casterSprite != null ? casterSprite.sortingLayerID : 0;
        int casterOrder = casterSprite != null ? casterSprite.sortingOrder : 0;

        for (int i = 0; i < blades.Count; i++)
        {
            var (visual, renderers) = blades[i];
            Vector2 direction = DirectionOnOrbit(angle, i);
            if (canShow)
            {
                visual.position = center + (Vector3)(direction * radius);
                if (definition.AlignVisualWithOrbit)
                {
                    Vector3 tangent = new(-direction.y, direction.x, 0f);
                    if (definition.AngularSpeed < 0f)
                        tangent = -tangent;
                    visual.rotation = Quaternion.LookRotation(Vector3.forward, tangent);
                }
            }

            int groundOrder = casterSort != null ? casterSort.OrderAt(visual.position.y) : casterOrder;
            // Keep the rear arc behind both layers of the caster, even near the sides.
            int order = IsInFront(direction, front)
                ? Mathf.Max(groundOrder, casterOrder + 1)
                : Mathf.Min(groundOrder, casterOrder - 2);
            foreach (Renderer renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.sortingLayerID = sortingLayer;
                    renderer.sortingOrder = order;
                    renderer.forceRenderingOff = !canShow;
                }
            }
        }
    }

    private void RefreshTalents()
    {
        if (talentRevision == attack.Talents.Revision)
            return;

        talentRevision = attack.Talents.Revision;
        guardSpinBonus = attack.Talents.Get(TalentEffect.OrbitalGuardSpin, definition);
        int count = definition.GetCount(attack);
        if (count != blades.Count)
            previousCheckAt = double.NegativeInfinity;

        while (blades.Count < count)
        {
            Transform visual = Instantiate(definition.VisualPrefab, transform).transform;
            blades.Add((visual, visual.GetComponentsInChildren<Renderer>(true)));
        }

        while (blades.Count > count)
        {
            int last = blades.Count - 1;
            Destroy(blades[last].Visual.gameObject);
            blades.RemoveAt(last);
        }
    }

    private double GetAngleDegrees(double now)
    {
        float speed = float.IsFinite(definition.AngularSpeed) ? definition.AngularSpeed : 0f;
        if (guardSpinBonus > 0f && attack.Talents.HasRecentShieldBlock((float)now, GuardSpinDuration))
            speed *= 1f + guardSpinBonus;

        // Advance from the last physics phase so speed changes never reset the orbit.
        return (angleDegrees + Math.Max(0d, now - angleAt) * speed) % 360d;
    }

    private Vector2 DirectionOnOrbit(float angle, int index)
    {
        float phase = angle + index * (2f * Mathf.PI / blades.Count);
        return new Vector2(Mathf.Cos(phase), Mathf.Sin(phase));
    }

    private Vector2 ForegroundDirection()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        // The Game camera tilts the physically nearer arc above the character's feet.
        // Use the lower screen semicircle to match the foreground of the billboard.
        Vector2 screenDown = gameplayCamera != null ? -(Vector2)gameplayCamera.transform.up : Vector2.down;
        return screenDown.sqrMagnitude > 0.0001f ? screenDown.normalized : Vector2.down;
    }

    private static bool IsInFront(Vector2 direction, Vector2 front)
    {
        return Vector2.Dot(direction, front) > 0.0001f;
    }

    private void RemoveExpiredHits(double now)
    {
        if (now < nextCleanupAt)
            return;

        nextCleanupAt = now + 1d;
        foreach (var hit in nextHitAt)
            if (hit.Key.IsDead || hit.Value <= now)
                expiredHits.Add(hit.Key);

        foreach (Health target in expiredHits)
            nextHitAt.Remove(target);
        expiredHits.Clear();
    }

    private void Remove()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (casterHealth != null)
            casterHealth.Died -= Remove;
    }
}
