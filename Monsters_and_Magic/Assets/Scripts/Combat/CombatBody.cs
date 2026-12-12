using System.Collections.Generic;
using UnityEngine;

internal interface ICombatBody
{
    CombatBody Body { get; }
}

internal sealed class CombatBody
{
    private const float KnockbackDeceleration = 28f;
    private const float ContactPadding = .005f;
    private const float MinimumStep = .00001f;
    private const int SlideChecks = 3;

    private readonly Rigidbody2D rigidbody;
    private readonly Collider2D footprint;
    private readonly ContactFilter2D contactFilter;
    private readonly List<RaycastHit2D> contacts = new(8);
    private Vector2 knockback;

    internal bool IsPhasing { get; set; }

    public CombatBody(Rigidbody2D rigidbody, Collider2D collider)
    {
        this.rigidbody = rigidbody;
        footprint = collider;
        // The hurtbox is also queried for blocking, without exchanging physics impulses.
        footprint.isTrigger = true;
        contactFilter = CreateSweepFilter(footprint.gameObject.layer);
        rigidbody.freezeRotation = true;
    }

    public void Move(Vector2 velocity, bool allowSliding = true)
    {
        rigidbody.linearVelocity = LimitToFreeSpace(velocity + knockback, allowSliding && knockback == Vector2.zero);
        knockback = Vector2.MoveTowards(knockback, Vector2.zero, KnockbackDeceleration * Time.fixedDeltaTime);
    }

    public void Push(Vector2 velocity)
    {
        if (!rigidbody.simulated)
            return;

        knockback = velocity;
        rigidbody.linearVelocity = LimitToFreeSpace(velocity, allowSliding: false);
    }

    public void Stop()
    {
        IsPhasing = false;
        knockback = Vector2.zero;
        rigidbody.linearVelocity = Vector2.zero;
    }

    internal static ContactFilter2D CreateSweepFilter(int layer)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(layer));
        return filter;
    }

    private Vector2 LimitToFreeSpace(Vector2 velocity, bool allowSliding)
    {
        if (!footprint.isActiveAndEnabled || !rigidbody.simulated)
            return Vector2.zero;

        float deltaTime = Time.fixedDeltaTime;
        Vector2 movement = velocity * deltaTime;
        for (int pass = 0; pass < SlideChecks; pass++)
        {
            float distance = movement.magnitude;
            if (distance <= MinimumStep)
                return Vector2.zero;

            Vector2 direction = movement / distance;
            // Both walkers can move this physics step, so check beyond our own travel.
            footprint.Cast(direction, contactFilter, contacts, distance * 2f + ContactPadding);
            Vector2 limitedMovement = movement;
            foreach (RaycastHit2D hit in contacts)
            {
                Collider2D other = hit.collider;
                if (other == null)
                    continue;

                bool creature = other.TryGetComponent(out ICombatBody otherBody);
                if (creature ? IsPhasing || otherBody.Body?.IsPhasing == true : other.isTrigger)
                    continue;

                Vector2 normal = hit.normal;
                if (hit.distance <= MinimumStep)
                {
                    ColliderDistance2D gap = footprint.Distance(other);
                    if (gap.isValid)
                        normal = gap.distance < 0f ? -gap.normal : gap.normal;
                }

                float towardContact = -Vector2.Dot(direction, normal);
                if (towardContact <= MinimumStep)
                    continue;

                float clearance = Mathf.Max(0f, hit.distance - ContactPadding);
                float advance = clearance * (creature ? .5f : 1f);
                if (!allowSliding)
                {
                    limitedMovement = Vector2.ClampMagnitude(limitedMovement, advance);
                    continue;
                }

                float allowedTowardContact = advance * towardContact;
                float extraApproach = -Vector2.Dot(limitedMovement, normal) - allowedTowardContact;
                if (extraApproach > 0f)
                    limitedMovement += normal * extraApproach;
            }

            if (!allowSliding)
                return limitedMovement / deltaTime;

            if ((limitedMovement - movement).sqrMagnitude <= MinimumStep * MinimumStep)
                break;

            movement = limitedMovement;
        }

        return movement / deltaTime;
    }
}
