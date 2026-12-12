using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public static class CombatTargets
{
    public static IDamageable Get(Collider2D collider, CombatTeam attacker) => Get(collider, attacker, false);

    private static IDamageable Get(Collider2D collider, CombatTeam team, bool alliesOnly)
    {
        if (collider == null)
            return null;

        IDamageable target = collider.GetComponentInParent<IDamageable>();
        return target?.Health is { IsDead: false } && (target.Team == team) == alliesOnly ? target : null;
    }

    internal static AreaTargets InCircle(Vector2 center, float radius, CombatTeam team,
        int layers = Physics2D.DefaultRaycastLayers)
    {
        // Preserve the physics engine's documented Z order for casts that resolve by depth.
        Collider2D[] sorted = Physics2D.OverlapCircleAll(center, radius, layers);
        return new AreaTargets(sorted, sorted.Length, team, false);
    }

    internal static AreaTargets InCircle(Vector2 center, float radius, CombatTeam team,
        ContactFilter2D filter, bool alliesOnly = false)
    {
        List<Collider2D> overlaps = ListPool<Collider2D>.Get();
        int count = Physics2D.OverlapCircle(center, radius, filter, overlaps);
        return new AreaTargets(overlaps, count, team, alliesOnly);
    }

    internal static AreaTargets AlongSegment(Vector2 from, Vector2 to, float radius, CombatTeam team)
    {
        Vector2 displacement = to - from;
        float length = displacement.magnitude;
        if (length <= .0001f)
            return InCircle(to, radius, team, ContactFilter2D.noFilter);

        float diameter = radius * 2f;
        float angle = Mathf.Atan2(displacement.y, displacement.x) * Mathf.Rad2Deg;
        List<Collider2D> overlaps = ListPool<Collider2D>.Get();
        int count = Physics2D.OverlapCapsule((from + to) * .5f, new Vector2(length + diameter, diameter),
            CapsuleDirection2D.Horizontal, angle, ContactFilter2D.noFilter, overlaps);
        return new AreaTargets(overlaps, count, team, false);
    }

    internal readonly struct AreaTarget
    {
        internal AreaTarget(IDamageable actor) => Actor = actor;

        internal IDamageable Actor { get; }
        internal Health Health => Actor.Health;
        internal Vector3 Position => ((Component)Actor).transform.position;
    }

    internal struct AreaTargets : IDisposable
    {
        private readonly IReadOnlyList<Collider2D> colliders;
        private readonly HashSet<Health> seen;
        private readonly int count;
        private readonly CombatTeam team;
        private readonly bool alliesOnly;
        private int index;

        public AreaTarget Current { get; private set; }

        internal AreaTargets(IReadOnlyList<Collider2D> colliders, int count, CombatTeam team, bool alliesOnly)
        {
            this.colliders = colliders;
            this.count = count;
            this.team = team;
            this.alliesOnly = alliesOnly;
            seen = HashSetPool<Health>.Get();
            index = 0;
            Current = default;
        }

        public AreaTargets GetEnumerator() => this;

        public bool MoveNext()
        {
            while (index < count)
            {
                // Earlier hits can kill or remove actors. Resolve the collider when consumed.
                IDamageable target = Get(colliders[index++], team, alliesOnly);
                if (target == null || !seen.Add(target.Health))
                    continue;

                Current = new AreaTarget(target);
                return true;
            }

            return false;
        }

        public void Dispose()
        {
            HashSetPool<Health>.Release(seen);
            if (colliders is List<Collider2D> pooled)
                ListPool<Collider2D>.Release(pooled);
        }
    }
}
