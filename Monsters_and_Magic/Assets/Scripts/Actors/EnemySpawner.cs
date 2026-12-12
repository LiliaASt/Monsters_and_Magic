using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemySpawner : MonoBehaviour
{
    private static readonly Plane GameplayPlane = new(Vector3.forward, 0f);
    private static readonly ContactFilter2D PlacementFilter = new() { useTriggers = true };
    private static readonly float[] PortalBearingOffsets = { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
    private const float StragglerDistance = 10f;
    private const float StragglerMinDistanceGain = 3.5f;
    private const float StragglerDeparturePadding = .08f;
    private const int HostileSummonCapacity = 12;
    internal const int DefaultFriendlySummonCapacity = 24;
    internal const int MaxFriendlySummonCapacity = 48;
    private const float UnitPlacementPadding = .02f;
    private const float TimedPortalMemberDelay = .18f;
    private const float MinimumLeadSpeed = .35f;
    private const float TimedPressureRefreshInterval = 1.2f;
    private const float TrailingEnemyDistance = 8f;
    private const float PressureThreatDistance = 5f;
    private const float GoldenAngle = 137.50776f;

    private readonly struct ArrivalLane
    {
        public readonly int Side;
        public readonly Vector2 Bearing;
        public readonly Vector2 Center;
        public readonly Vector2 Tangent;

        public ArrivalLane(int side, Vector2 bearing, Vector2 center, Vector2 tangent)
        {
            Side = side;
            Bearing = bearing;
            Center = center;
            Tangent = tangent;
        }
    }

    private sealed class PortalSpawn
    {
        public Coroutine Routine;
        public GameObject Portal;
        public bool Cancelled;
        public int PendingSpecialCount;
    }

    [SerializeField] private HeroActor hero;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private float spawnMargin = 3f;
    [SerializeField] private float portalMinDistance = 2.5f;

    private readonly List<EnemyActor> alive = new();
    private readonly List<EnemyActor> allies = new();
    private readonly List<PortalSpawn> portalSpawns = new();
    private readonly List<Collider2D> placementOverlaps = new(8);
    private readonly Dictionary<EnemyActor, int> summonReservations = new();
    private readonly Dictionary<CombatTeam, int> summonSlots = new();

    private GameObject portalPrefab;
    private float portalDelay;
    private int pendingCount;
    private float nextEdgeAngle;
    private float nextPortalAngle;
    private int timedArrivalIndex;
    private float nextPressureRefreshTime;

    public int AliveCount => alive.Count;
    public int OccupiedCount => alive.Count + pendingCount;
    internal bool HasActivePortal => portalSpawns.Count > 0;
    internal bool HasPendingSpecial => portalSpawns.Exists(spawn => spawn.PendingSpecialCount > 0);
    internal bool KeepHostilesForWaveClearance { get; set; }

    public event Action<EnemyActor> Spawned;
    internal event Action Despawned;

    private void Awake()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;
    }

    private void OnDisable() => CancelPortalSpawns();

    public void Configure(WaveRules rules)
    {
        CancelPortalSpawns();
        portalPrefab = rules.portalPrefab;
        portalDelay = rules.portalDelay;
        nextEdgeAngle = Random.Range(0f, 360f);
        nextPortalAngle = Random.Range(0f, 360f);
        timedArrivalIndex = 0;
        nextPressureRefreshTime = 0f;
    }

    public EnemyActor Spawn(EnemyConfig config)
    {
        ArrivalLane lane = EdgeLane(NextAmbientBearing(ref nextEdgeAngle));
        return Spawn(config, lane.Center, stayOutsideView: true);
    }

    internal int SpawnEdgePack(EnemySpawnEntry entry, int available)
    {
        if (!isActiveAndEnabled || entry?.enemy == null || entry.enemy.prefab == null || available <= 0)
            return 0;

        int count = Mathf.Min(Mathf.Max(1, entry.packSize), available);
        ArrivalLane primary = NextTimedArrivalLane();
        int occupancyLimit = OccupiedCount + available;
        if (!entry.splitAcrossEdges || count == 1)
            return SpawnPackLane(entry, count, primary, occupancyLimit);

        int leadingCount = (count + 1) / 2;
        ArrivalLane flank = SecondArrivalLane(primary);
        int spawned = SpawnPackLane(entry, leadingCount, primary, occupancyLimit);
        return spawned + SpawnPackLane(entry, count - leadingCount, flank, occupancyLimit);
    }

    private int SpawnPackLane(EnemySpawnEntry entry, int count, ArrivalLane lane, int occupancyLimit)
    {
        if (!isActiveAndEnabled || OccupiedCount >= occupancyLimit)
            return 0;

        float spacing = float.IsFinite(entry.packSpacing) && entry.packSpacing > 0f
            ? entry.packSpacing
            : EnemySpawnEntry.DefaultPackSpacing;
        float halfWidth = (count - 1) * spacing * .5f;
        int spawned = 0;
        for (; spawned < count && OccupiedCount < occupancyLimit && isActiveAndEnabled; spawned++)
        {
            float offset = spawned * spacing - halfWidth;
            Spawn(entry.enemy, lane.Center + lane.Tangent * offset, stayOutsideView: true);
        }

        return spawned;
    }

    public int Spawn(SpawnGroupConfig group) => QueuePortal(group, int.MaxValue, 0f);

    internal int SpawnTimedPortal(SpawnGroupConfig group, int maxMembers, int maxSpecialMembers = int.MaxValue,
        Action<EnemyConfig> onMemberSpawned = null)
    {
        return HasActivePortal ? 0 : QueuePortal(group, maxMembers, TimedPortalMemberDelay, maxSpecialMembers, onMemberSpawned);
    }

    private int QueuePortal(SpawnGroupConfig group, int maxMembers, float memberDelay,
        int maxSpecialMembers = int.MaxValue, Action<EnemyConfig> onMemberSpawned = null)
    {
        if (!isActiveAndEnabled || group?.entries == null || maxMembers <= 0)
            return 0;

        var members = new List<EnemyConfig>();
        int specialCount = 0;
        foreach (SpawnGroupEntry entry in group.entries)
        {
            if (entry?.enemy == null || entry.enemy.prefab == null)
                continue;

            int count = Mathf.Min(entry.count, maxMembers - members.Count);
            if (entry.enemy.isSpecial)
            {
                count = Mathf.Clamp(count, 0, maxSpecialMembers - specialCount);
                specialCount += count;
            }
            for (int i = 0; i < count; i++)
                members.Add(entry.enemy);
            if (members.Count == maxMembers)
                break;
        }

        if (members.Count == 0)
            return 0;

        var spawn = new PortalSpawn { PendingSpecialCount = specialCount };
        portalSpawns.Add(spawn);
        pendingCount += members.Count;
        spawn.Routine = StartCoroutine(SpawnGroup(spawn, group, members, memberDelay, onMemberSpawned));
        return members.Count;
    }

    internal EnemyActor TrySpawnHatchery(EnemyConfig shell, EnemyConfig contents, CombatTeam team,
        Vector2 position, int count, float delay, (StatusEffectKind Kind, float Radius) targetPreference = default,
        (AttackImpact Impact, float Radius) hatchAreaEffect = default,
        int friendlyCapacity = DefaultFriendlySummonCapacity, SummonGrowth growth = null)
    {
        int capacity = team == CombatTeam.Player
            ? Mathf.Clamp(friendlyCapacity, 1, MaxFriendlySummonCapacity) : HostileSummonCapacity;
        int available = capacity - SlotsInUse(team);
        int reserve = team == CombatTeam.Player ? Mathf.Min(count, available) : count;
        if (reserve <= 0 || reserve > available || shell?.prefab == null || contents?.prefab == null)
            return null;

        EnemyActor container = Spawn(shell, position, team: team, reservedSlots: reserve);
        StartCoroutine(Hatch(container, contents, reserve, Mathf.Max(.1f, delay), targetPreference, hatchAreaEffect, growth));
        return container;
    }

    private IEnumerator Hatch(EnemyActor container, EnemyConfig contents, int count, float delay,
        (StatusEffectKind Kind, float Radius) targetPreference, (AttackImpact Impact, float Radius) hatchAreaEffect,
        SummonGrowth growth)
    {
        yield return new WaitForSeconds(delay);
        if (container == null || !container.isActiveAndEnabled || container.IsDead)
            yield break;

        Vector2 center = container.Origin.position;
        CombatTeam team = container.Team;
        container.GetComponent<Rigidbody2D>().simulated = false;
        try
        {
            if (hatchAreaEffect.Radius > 0f && float.IsFinite(hatchAreaEffect.Radius))
                foreach (var target in CombatTargets.InCircle(center, hatchAreaEffect.Radius, team, ContactFilter2D.noFilter))
                    hatchAreaEffect.Impact.TryApplyStatus(target.Health);

            for (int i = 0; i < count && container != null && container.isActiveAndEnabled && !container.IsDead; i++)
            {
                float angle = 2f * Mathf.PI * i / count;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .45f;
                Spawn(contents, center + offset, team: team, reservedSlots: 1,
                    targetPreference: targetPreference, growth: growth, reservationOwner: container);
            }
        }
        finally
        {
            if (container != null)
                container.Despawn();
        }
    }

    public void Stop()
    {
        CancelPortalSpawns();
        StopAllCoroutines();
    }

    internal void StopWavePortals() => CancelPortalSpawns();

    private void CancelPortalSpawns()
    {
        foreach (PortalSpawn spawn in portalSpawns)
        {
            spawn.Cancelled = true;
            if (spawn.Routine != null)
                StopCoroutine(spawn.Routine);
            ClosePortal(spawn);
        }

        portalSpawns.Clear();
        pendingCount = 0;
    }

    private void ClosePortal(PortalSpawn spawn)
    {
        if (spawn.Portal == null)
            return;

        Destroy(spawn.Portal);
        spawn.Portal = null;
    }

    internal void CancelCasts()
    {
        CancelCasts(alive);
        CancelCasts(allies);
    }

    private static void CancelCasts(List<EnemyActor> units)
    {
        foreach (EnemyActor unit in units)
            if (unit != null)
                unit.CancelCast();
    }

    internal void TryReturnStraggler()
    {
        if (hero == null || hero.Health == null || hero.IsDead || gameplayCamera == null)
            return;

        Vector2 origin = hero.Origin.position;
        EnemyActor farthest = FindOffscreenHostile(origin, StragglerDistance, Vector2.zero, out Bounds renderedBounds);
        if (farthest == null)
            return;

        float minimum = Mathf.Max(4.5f, portalMinDistance + .75f);
        float maximum = Vector2.Distance(origin, farthest.Origin.position) - StragglerMinDistanceGain;
        int firstSide = Random.Range(0, 4);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int side = (firstSide + attempt / 2) % 4;
            float margin = Mathf.Max(spawnMargin, 1.5f) + attempt % 2;
            if (!TryGetOffscreenPosition(side, Random.Range(.14f, .86f), margin, out Vector2 position))
                continue;

            float distanceSquared = (position - origin).sqrMagnitude;
            if (distanceSquared < minimum * minimum || distanceSquared > maximum * maximum)
                continue;

            if (TryMoveOffscreenHostile(farthest, renderedBounds, position))
                return;
        }
    }

    internal void RefreshTimedPressure()
    {
        if (KeepHostilesForWaveClearance || Time.time < nextPressureRefreshTime ||
            !TryGetMovingHeroDirection(out Vector2 heading))
            return;

        nextPressureRefreshTime = Time.time + TimedPressureRefreshInterval;
        Vector2 origin = hero.Origin.position;
        foreach (EnemyActor enemy in alive)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead || enemy.Config.movement == EnemyMovement.Stationary)
                continue;

            Vector2 offset = (Vector2)enemy.Origin.position - origin;
            if (offset.sqrMagnitude < PressureThreatDistance * PressureThreatDistance && Vector2.Dot(offset.normalized, heading) >= .5f)
                return;
        }

        EnemyActor trailing = FindOffscreenHostile(origin, TrailingEnemyDistance, heading, out Bounds renderedBounds);
        if (trailing == null)
            return;

        // Fill a gap in front, using either flank if the nearest edge is obstructed.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            float angle = attempt switch { 0 => 0f, 1 => -38f, 2 => 38f, 3 => -62f, _ => 62f };
            Vector2 approach = Quaternion.Euler(0f, 0f, angle) * heading;
            if (TryGetArrivalLane(approach, Vector2.zero, out int side, out float along) &&
                TryGetOffscreenPosition(side, Mathf.Clamp(along, .14f, .86f), spawnMargin * .55f, out Vector2 position) &&
                Vector2.Dot(position - origin, heading) >= 4.5f && TryMoveOffscreenHostile(trailing, renderedBounds, position))
                return;
        }
    }

    private EnemyActor FindOffscreenHostile(Vector2 origin, float minimumDistance, Vector2 escapeHeading,
        out Bounds renderedBounds)
    {
        bool behindOnly = escapeHeading != Vector2.zero;
        EnemyActor farthest = null;
        renderedBounds = default;
        float farthestDistanceSquared = minimumDistance * minimumDistance;
        foreach (EnemyActor enemy in alive)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead || enemy.IsFlanking || enemy.IsUsingMovementAbility ||
                enemy.Config.movement == EnemyMovement.Stationary || behindOnly && summonReservations.ContainsKey(enemy))
                continue;

            Vector2 position = enemy.Origin.position;
            Vector2 offset = position - origin;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared <= farthestDistanceSquared || !IsOutsideView(position, StragglerDeparturePadding) ||
                behindOnly && Vector2.Dot(offset, escapeHeading) > -minimumDistance * .5f)
                continue;

            SpriteRenderer renderer = enemy.VisualSprite;
            Bounds bounds = renderer != null ? renderer.bounds : new Bounds(enemy.Origin.position, Vector3.one);
            if (!IsOutsideView(bounds, Vector2.zero, StragglerDeparturePadding))
                continue;

            farthest = enemy;
            renderedBounds = bounds;
            farthestDistanceSquared = distanceSquared;
        }

        return farthest;
    }

    private bool TryMoveOffscreenHostile(EnemyActor enemy, Bounds renderedBounds, Vector2 position)
    {
        ChunkManager world = ChunkManager.Instance;
        if ((world != null && world.IsPositionBlocked(position)) ||
            !IsOutsideView(renderedBounds, position - (Vector2)enemy.Origin.position, .015f))
            return false;

        Collider2D footprint = enemy.GetComponent<Collider2D>();
        var (footprintOffset, footprintRadius) = GetPlacementCircle(footprint);
        if (HasOccupant(position + footprintOffset, footprintRadius, footprint))
            return false;

        enemy.CancelCast();
        Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = position;
        enemy.transform.position = new Vector3(position.x, position.y, enemy.transform.position.z);
        return true;
    }

    private bool IsOutsideView(Bounds bounds, Vector2 offset, float padding)
    {
        bounds.center += (Vector3)offset;
        Vector3 min = bounds.min, max = bounds.max;
        bool left = true, right = true, below = true, above = true;
        for (int corner = 0; corner < 8; corner++)
        {
            var point = new Vector3((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y,
                (corner & 4) == 0 ? min.z : max.z);
            Vector3 viewport = gameplayCamera.WorldToViewportPoint(point);
            left &= viewport.x < -padding;
            right &= viewport.x > 1f + padding;
            below &= viewport.y < -padding;
            above &= viewport.y > 1f + padding;
        }

        return left || right || below || above;
    }

    private void LateUpdate()
    {
        RemoveDestroyed(alive, CombatTeam.Enemy);
        RemoveDestroyed(allies, CombatTeam.Player);
    }

    private void RemoveDestroyed(List<EnemyActor> units, CombatTeam team)
    {
        for (int i = units.Count - 1; i >= 0; i--)
        {
            EnemyActor unit = units[i];
            if (unit == null)
            {
                units.RemoveAt(i);
                ReleaseReservation(unit, team);
            }
        }
    }

    private IEnumerator SpawnGroup(PortalSpawn spawn, SpawnGroupConfig group, List<EnemyConfig> members,
        float memberDelay, Action<EnemyConfig> onMemberSpawned)
    {
        Vector2 center = GetPortalPosition(group.spread);

        if (portalPrefab != null)
            spawn.Portal = Instantiate(portalPrefab, center, Quaternion.identity);

        if (spawn.Cancelled)
        {
            ClosePortal(spawn);
            yield break;
        }

        yield return new WaitForSeconds(portalDelay);

        WaitForSeconds stagger = memberDelay > 0f ? new WaitForSeconds(memberDelay) : null;
        if (stagger == null)
            ClosePortal(spawn);

        float heading = group.evenSpacing ? Random.Range(0f, 2f * Mathf.PI) : 0f;
        for (int member = 0; member < members.Count; member++)
        {
            if (spawn.Cancelled)
                yield break;

            Vector2 offset = group.evenSpacing
                ? EvenOffset(member, members.Count, heading)
                : Random.insideUnitCircle;
            EnemyConfig config = members[member];
            pendingCount--;
            Spawn(config, center + offset * group.spread);
            if (config.isSpecial)
                spawn.PendingSpecialCount--;
            onMemberSpawned?.Invoke(config);
            if (!spawn.Cancelled && stagger != null && member + 1 < members.Count)
                yield return stagger;
        }

        ClosePortal(spawn);
        portalSpawns.Remove(spawn);
    }

    private static Vector2 EvenOffset(int index, int count, float heading)
    {
        // A golden-angle spiral spaces initial positions across the whole disk.
        const float goldenAngle = 2.3999632f;
        float angle = heading + index * goldenAngle;
        float radius = Mathf.Sqrt((index + .5f) / count);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    private EnemyActor Spawn(EnemyConfig config, Vector2 position, bool stayOutsideView = false,
        CombatTeam team = CombatTeam.Enemy, int reservedSlots = 0,
        (StatusEffectKind Kind, float Radius) targetPreference = default, SummonGrowth growth = null,
        EnemyActor reservationOwner = null)
    {
        Vector2 start = FindFreePosition(position, config.prefab.GetComponent<Collider2D>(), stayOutsideView);
        EnemyActor enemy = Instantiate(config.prefab, start, Quaternion.identity);
        enemy.Initialize(config, hero, gameplayCamera, this, team, targetPreference);
        if (growth != null)
            enemy.SetSummonGrowth(growth);
        enemy.Died += HandleDied;
        enemy.Despawned += HandleDespawned;
        Roster(team).Add(enemy);
        if (reservedSlots > 0)
        {
            summonReservations.Add(enemy, reservedSlots);
            if (reservationOwner != null)
                summonReservations[reservationOwner] -= reservedSlots;
            else
                summonSlots[team] = SlotsInUse(team) + reservedSlots;

            if (team == CombatTeam.Player)
                enemy.ShowSummonMarker();
        }
        Spawned?.Invoke(enemy);
        return enemy;
    }

    /// <summary>
    /// Searches nearby free space before placing a creature, keeping existing units in place.
    /// </summary>
    private Vector2 FindFreePosition(Vector2 position, Collider2D footprint, bool stayOutsideView)
    {
        ChunkManager world = ChunkManager.Instance;
        var (footprintOffset, footprintRadius) = GetPlacementCircle(footprint);
        bool blockedByTerrain = world != null && world.IsPositionBlocked(position);

        if (!blockedByTerrain && !HasOccupant(position + footprintOffset, footprintRadius))
            return position;

        float spacing = Mathf.Max(blockedByTerrain ? 1.5f : .45f, 2f * footprintRadius + UnitPlacementPadding);
        for (int ring = 1; ring <= 6; ring++)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, i * 45f) * Vector2.right;
                Vector2 candidate = position + direction * (spacing * ring);

                if ((world == null || !world.IsPositionBlocked(candidate)) &&
                    (!stayOutsideView || IsOutsideView(candidate)) &&
                    !HasOccupant(candidate + footprintOffset, footprintRadius))
                    return candidate;
            }
        }

        // Keep the wave quota attainable even if no local spawn point is available.
        return position;
    }

    private bool HasOccupant(Vector2 center, float radius, Collider2D ignored = null)
    {
        int count = Physics2D.OverlapCircle(center, radius + UnitPlacementPadding, PlacementFilter, placementOverlaps);
        for (int i = 0; i < count; i++)
        {
            Collider2D collider = placementOverlaps[i];
            if (collider == ignored)
                continue;

            IDamageable occupant = collider.GetComponentInParent<IDamageable>();
            if (occupant is ICombatBody && occupant.Health is { IsDead: false })
                return true;
        }

        return false;
    }

    private static (Vector2 offset, float radius) GetPlacementCircle(Collider2D collider)
    {
        if (collider is CircleCollider2D circle)
        {
            Vector3 scale = circle.transform.lossyScale;
            float radius = circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            return (circle.transform.TransformVector(circle.offset), radius);
        }

        Vector2 extents = collider.bounds.extents;
        return (collider.transform.TransformVector(collider.offset), extents.sqrMagnitude > 0f ? extents.magnitude : .5f);
    }

    private ArrivalLane EdgeLane(Vector2 bearing, float alongOffset = 0f)
    {
        float margin = Mathf.Max(.2f, spawnMargin);
        // Intersect a world-space bearing with the viewport expanded by the ground-space margin.
        // Computing the conversion from the projected ground plane includes aspect ratio and tilt.
        if (TryGetGroundProjection(out Vector2 horizontal, out Vector2 vertical, out Vector2 unitsToViewport))
        {
            Vector2 inset = -unitsToViewport * margin;
            if (TryGetArrivalLane(bearing, inset, out int side, out float along) &&
                TryGetGroundPoint(EdgePoint(side, Mathf.Clamp01(along + alongOffset), inset), out Vector2 center))
                return new ArrivalLane(side, bearing, center, (side < 2 ? vertical : horizontal).normalized);
        }

        int fallbackSide = Mathf.Abs(bearing.x) > Mathf.Abs(bearing.y)
            ? (bearing.x < 0f ? 0 : 1)
            : (bearing.y < 0f ? 2 : 3);
        Vector2 fallbackCenter = (Vector2)hero.Origin.position + bearing * (8f + margin);
        return new ArrivalLane(fallbackSide, bearing, fallbackCenter, new Vector2(-bearing.y, bearing.x));
    }

    private ArrivalLane NextTimedArrivalLane()
    {
        if (TryGetMovingHeroDirection(out Vector2 heading))
        {
            int arrival = timedArrivalIndex;
            timedArrivalIndex = (arrival + 1) % 5;
            float flankAngle = arrival switch { 1 => 65f, 4 => -65f, _ => 0f };
            if (arrival != 2)
                return EdgeLane(Quaternion.Euler(0f, 0f, flankAngle) * heading, Random.Range(-.08f, .08f));
        }

        return EdgeLane(NextAmbientBearing(ref nextEdgeAngle));
    }

    private ArrivalLane SecondArrivalLane(ArrivalLane primary)
    {
        if (TryGetMovingHeroDirection(out Vector2 heading))
        {
            float flankAngle = Random.value < .5f ? -65f : 65f;
            ArrivalLane firstFlank = EdgeLane(Quaternion.Euler(0f, 0f, flankAngle) * heading);
            if (firstFlank.Side != primary.Side)
                return firstFlank;

            ArrivalLane otherFlank = EdgeLane(Quaternion.Euler(0f, 0f, -flankAngle) * heading);
            if (otherFlank.Side != primary.Side)
                return otherFlank;
        }

        return EdgeLane(-primary.Bearing);
    }

    private bool TryGetMovingHeroDirection(out Vector2 heading)
    {
        heading = Vector2.zero;
        if (hero == null || hero.Health is not { IsDead: false } || gameplayCamera == null ||
            !hero.TryGetComponent(out Rigidbody2D body))
            return false;

        Vector2 velocity = body.linearVelocity;
        if (velocity.sqrMagnitude < MinimumLeadSpeed * MinimumLeadSpeed)
            return false;

        heading = velocity.normalized;
        return true;
    }

    private bool TryGetArrivalLane(Vector2 heading, Vector2 inset, out int side, out float along)
    {
        side = 0;
        along = .5f;
        Vector3 position = hero.Origin.position;
        Vector2 start = gameplayCamera.WorldToViewportPoint(position);
        Vector2 direction = (Vector2)gameplayCamera.WorldToViewportPoint(position + (Vector3)heading) - start;
        if (direction.sqrMagnitude < .00000001f)
            return false;

        Vector2 max = Vector2.one - inset;
        start = Vector2.Max(inset, Vector2.Min(start, max));
        float sideX = Mathf.Abs(direction.x) > .00001f
            ? ((direction.x > 0f ? max.x : inset.x) - start.x) / direction.x : float.PositiveInfinity;
        float sideY = Mathf.Abs(direction.y) > .00001f
            ? ((direction.y > 0f ? max.y : inset.y) - start.y) / direction.y : float.PositiveInfinity;

        if (sideX <= sideY)
        {
            side = direction.x > 0f ? 1 : 0;
            along = Mathf.InverseLerp(inset.y, max.y, start.y + direction.y * sideX);
        }
        else
        {
            side = direction.y > 0f ? 3 : 2;
            along = Mathf.InverseLerp(inset.x, max.x, start.x + direction.x * sideY);
        }

        return true;
    }

    private bool TryGetOffscreenPosition(int side, float along, float margin, out Vector2 position)
    {
        position = default;
        if (!TryGetGroundPoint(EdgePoint(side, along, Vector2.zero), out Vector2 edge) ||
            !TryGetGroundPoint(EdgePoint(side, along, Vector2.one * .1f), out Vector2 inside))
            return false;

        position = edge + (edge - inside).normalized * Mathf.Max(.2f, margin);
        return true;
    }

    private bool IsOutsideView(Vector2 point, float padding = 0f)
    {
        if (gameplayCamera == null)
            return true;

        Vector3 screenPoint = gameplayCamera.WorldToViewportPoint(point);
        return screenPoint.x < -padding || screenPoint.x > 1f + padding ||
            screenPoint.y < -padding || screenPoint.y > 1f + padding;
    }

    private Vector2 GetPortalPosition(float spread)
    {
        Vector2 bearing = NextAmbientBearing(ref nextPortalAngle);
        Vector2 origin = hero.Origin.position;
        float clearance = portalMinDistance + spread;
        if (!TryGetGroundProjection(out _, out _, out Vector2 unitsToViewport) ||
            !TryGetGroundPoint(Vector2.one * .5f, out Vector2 viewCenter))
            return origin + bearing * clearance;

        float padding = spread + .55f;
        Vector2 inset = new(
            Mathf.Clamp(padding * unitsToViewport.x, .08f, .32f),
            Mathf.Clamp(padding * unitsToViewport.y, .08f, .32f));
        Vector2? visibleFallback = null;
        Vector2? bestAvailable = null;
        float bestDistance = -1f;
        float clearanceSquared = clearance * clearance;
        ChunkManager world = ChunkManager.Instance;
        float turnSign = Random.value < .5f ? 1f : -1f;
        foreach (float offset in PortalBearingOffsets)
        {
            Vector2 candidate = Quaternion.Euler(0f, 0f, offset * turnSign) * bearing;
            if (!TryGetArrivalLane(candidate, inset, out int side, out float along) ||
                !TryGetGroundPoint(EdgePoint(side, along, inset), out Vector2 edge))
                continue;

            visibleFallback ??= edge;
            for (int step = 0; step < 3; step++)
            {
                // Look inward when terrain blocks the visible boundary in this direction.
                Vector2 point = Vector2.Lerp(edge, viewCenter, step * .2f);
                if (world != null && world.IsPositionBlocked(point))
                    continue;

                float distance = (point - origin).sqrMagnitude;
                if (distance >= clearanceSquared)
                    return point;

                if (distance > bestDistance)
                {
                    bestAvailable = point;
                    bestDistance = distance;
                }
            }
        }

        return bestAvailable ?? visibleFallback ?? viewCenter;
    }

    private bool TryGetGroundProjection(out Vector2 horizontal, out Vector2 vertical, out Vector2 unitsToViewport)
    {
        horizontal = vertical = unitsToViewport = default;
        if (!TryGetGroundPoint(new Vector2(0f, .5f), out Vector2 left) ||
            !TryGetGroundPoint(new Vector2(1f, .5f), out Vector2 right) ||
            !TryGetGroundPoint(new Vector2(.5f, 0f), out Vector2 bottom) ||
            !TryGetGroundPoint(new Vector2(.5f, 1f), out Vector2 top))
            return false;

        horizontal = right - left;
        vertical = top - bottom;
        float area = Mathf.Abs(horizontal.x * vertical.y - horizontal.y * vertical.x);
        if (area <= .0001f)
            return false;

        unitsToViewport = new Vector2(vertical.magnitude, horizontal.magnitude) / area;
        return true;
    }

    private bool TryGetGroundPoint(Vector2 viewport, out Vector2 position)
    {
        position = default;
        if (gameplayCamera == null)
            return false;

        // A constant camera depth is not the ground plane when the camera is tilted.
        Ray ray = gameplayCamera.ViewportPointToRay(viewport);
        if (!GameplayPlane.Raycast(ray, out float distance))
            return false;

        position = ray.GetPoint(distance);
        return true;
    }

    private static Vector2 NextAmbientBearing(ref float angle)
    {
        // A randomized rotation spreads runs of arrivals around the hero without repeating a fixed pattern.
        float radians = (angle + Random.Range(-8f, 8f)) * Mathf.Deg2Rad;
        angle = Mathf.Repeat(angle + GoldenAngle, 360f);
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static Vector2 EdgePoint(int side, float along, Vector2 inset)
    {
        float x = Mathf.Lerp(inset.x, 1f - inset.x, along);
        float y = Mathf.Lerp(inset.y, 1f - inset.y, along);
        return side switch
        {
            0 => new Vector2(inset.x, y),
            1 => new Vector2(1f - inset.x, y),
            2 => new Vector2(x, inset.y),
            _ => new Vector2(x, 1f - inset.y),
        };
    }

    private void HandleDied(EnemyActor enemy) => StopTracking(enemy);

    private void HandleDespawned(EnemyActor enemy)
    {
        bool summoned = StopTracking(enemy);
        if (enemy.Team == CombatTeam.Enemy && !summoned)
            Despawned?.Invoke();
    }

    private bool StopTracking(EnemyActor enemy)
    {
        enemy.Died -= HandleDied;
        enemy.Despawned -= HandleDespawned;
        Roster(enemy.Team).Remove(enemy);
        return ReleaseReservation(enemy, enemy.Team);
    }

    private List<EnemyActor> Roster(CombatTeam team) => team == CombatTeam.Enemy ? alive : allies;

    private int SlotsInUse(CombatTeam team) =>
        summonSlots.TryGetValue(team, out int slots) ? slots : 0;

    private bool ReleaseReservation(EnemyActor enemy, CombatTeam team)
    {
        if (!summonReservations.Remove(enemy, out int slots))
            return false;

        summonSlots[team] -= slots;
        return true;
    }
}
