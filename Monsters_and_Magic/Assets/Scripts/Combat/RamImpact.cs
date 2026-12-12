using System.Collections.Generic;
using UnityEngine;

internal sealed class RamImpact
{
    private const float AllyClearanceLeadTime = .12f;

    private readonly IAttackSource source;
    private readonly Collider2D collider;
    private readonly AttackInstance attack;
    private readonly float knockbackSpeed;
    private readonly bool isRam;
    private readonly HashSet<Health> hitTargets = new();
    private readonly List<RaycastHit2D> contacts = new();
    private bool rushing;

    public RamImpact(IAttackSource source, AttackInstance attack, float knockbackSpeed, bool isRam)
    {
        this.source = source;
        this.attack = attack;
        this.knockbackSpeed = knockbackSpeed;
        this.isRam = isRam;
        collider = source.Origin.GetComponent<Collider2D>();
    }

    public void Rush(Vector2 velocity, float seconds)
    {
        if (!rushing)
        {
            if (isRam)
                source.Health.SetInvulnerability(this, true);
            rushing = true;
        }

        if (collider == null || !collider.isActiveAndEnabled || velocity.sqrMagnitude <= 0f)
            return;

        float speed = velocity.magnitude;
        Vector2 direction = velocity / speed;
        float impactDistance = speed * seconds + Physics2D.defaultContactOffset * 2f;
        float clearanceDistance = isRam && knockbackSpeed > 0f ? speed * AllyClearanceLeadTime : 0f;
        ContactFilter2D filter = CombatBody.CreateSweepFilter(collider.gameObject.layer);
        collider.Cast(direction, filter, contacts, Mathf.Max(impactDistance, clearanceDistance));
        contacts.Sort(static (first, second) => first.distance.CompareTo(second.distance));

        foreach (RaycastHit2D contact in contacts)
        {
            if (contact.collider == null)
                continue;

            IDamageable target = contact.collider.GetComponentInParent<IDamageable>();
            if (target == null)
            {
                if (!contact.collider.isTrigger)
                    break;
                continue;
            }

            Health health = target.Health;
            bool friendly = target.Team == source.Team;
            if (friendly && !isRam)
                continue;
            if (!friendly && contact.distance > impactDistance)
                break;

            if (health is not { IsDead: false, IsInvulnerable: false } || !hitTargets.Add(health))
                continue;

            Vector2 pushDirection = direction;
            if (friendly)
            {
                Vector2 side = new(-direction.y, direction.x);
                Vector2 offset = contact.collider.bounds.center - collider.bounds.center;
                pushDirection = Vector2.Dot(offset, side) < 0f ? -side : side;
            }
            else
                attack.Impact.Apply(health, attack.Stats.damage);

            if (!health.IsDead && target is ICombatBody body && knockbackSpeed > 0f)
                body.Body.Push(pushDirection * knockbackSpeed);
        }
    }

    public void Stop()
    {
        if (!rushing)
            return;

        if (isRam)
            source.Health.SetInvulnerability(this, false);
        hitTargets.Clear();
        rushing = false;
    }
}
