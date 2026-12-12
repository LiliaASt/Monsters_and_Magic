using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class WaveManager : MonoBehaviour
{
    private const int MaxSpawnsPerFrame = 16;
    private const int MaxStragglers = 3;
    private const float StragglerGraceSeconds = 1.35f;
    private const float PickupFlightSeconds = .45f;

    [SerializeField] private EnemySpawner spawner;

    private readonly WaveGenerator generator = new();
    private readonly Queue<SpawnGroupConfig> forcedGroups = new();
    private AttractedPickup[] pickups = Array.Empty<AttractedPickup>();

    private WaveRules rules;
    private WaveState wave;
    private int waveCount;
    private int waveNumber;
    private int completedWaveNumber;
    private int spawned;
    private long ordinarySpawnCredit;
    private float elapsed;
    private float spawnTimer;
    private float nextPortalAt;
    private float transitionTimer;
    private float stragglerTimer;
    private float pickupFlightTime;
    private bool transitioning;
    private bool spawnsStopped;
    private Action goalCompletion;

    public WaveState CurrentWave => wave;
    public int? RemainingWaves => waveCount > 0 ? Mathf.Max(0, waveCount - completedWaveNumber) : null;
    public float? RemainingWaveTime => wave?.SurviveByTime == true
        ? (IsRunning ? Mathf.Max(0f, wave.Duration - elapsed) : 0f)
        : null;
    public int RemainingEnemies => IsRunning
        ? (wave.SurviveByTime ? spawner.OccupiedCount : Mathf.Max(0, wave.EnemyCount - spawned + spawner.OccupiedCount))
        : 0;
    public bool IsRunning { get; private set; }
    public bool IsClearingTimedWave { get; private set; }
    public bool IsCompleted { get; private set; }

    public event Action<WaveState> WaveStarted;
    public event Action<WaveState> WaveCompleted;
    public event Action Completed;

    public void Initialize(WaveRules rules, int waveCount)
    {
        Stop();
        this.rules = rules;
        this.waveCount = waveCount;
        waveNumber = 0;
        completedWaveNumber = 0;
        IsCompleted = false;
        spawnsStopped = false;
        spawner.Despawned -= HandleDespawned;
        spawner.Despawned += HandleDespawned;
        spawner.Configure(rules);
        StartNextWave();
    }

    private void OnDestroy()
    {
        Stop();
        if (spawner != null)
            spawner.Despawned -= HandleDespawned;
    }

    private void HandleDespawned()
    {
        if (IsRunning && spawned > 0)
            spawned--;
    }

    public void Stop()
    {
        IsRunning = false;
        SetTimedClearance(false);
        transitioning = false;
        goalCompletion = null;
        foreach (AttractedPickup pickup in pickups)
            if (pickup != null)
                pickup.CancelWaveSweep();
        pickups = Array.Empty<AttractedPickup>();
    }

    internal void StopSpawning() => spawnsStopped = true;

    private bool CanSpawnTimedSpecial => ordinarySpawnCredit >= rules.ordinaryPerSpecial && !spawner.HasPendingSpecial;

    internal void SweepBeforeCompletion(Action onCompleted, bool animate = true)
    {
        if (goalCompletion != null || IsCompleted)
            return;

        StopSpawning();
        IsRunning = false;
        goalCompletion = onCompleted;
        if (!transitioning)
            BeginTransition(0f);

        if (!animate)
            pickupFlightTime = PickupFlightSeconds;
        if (pickups.Length == 0 || !animate)
            UpdateTransition(0f);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return;

        if (transitioning)
        {
            UpdateTransition(deltaTime);
            return;
        }

        if (!IsRunning)
            return;

        elapsed += deltaTime;
        if (wave.SurviveByTime && !spawnsStopped)
        {
            UpdateTimedWave(deltaTime);
            return;
        }

        if (!spawnsStopped)
            UpdateSpawns(deltaTime);
        UpdateStragglers(deltaTime);

        if (!spawnsStopped && CanCompleteWave())
            CompleteWave();
    }

    private void UpdateTimedWave(float deltaTime)
    {
        if (elapsed < wave.Duration)
        {
            UpdateTimedSpawns(deltaTime);
            return;
        }

        if (!IsClearingTimedWave)
        {
            SetTimedClearance(true);
            spawner.StopWavePortals();
        }

        if (spawner.OccupiedCount == 0)
            CompleteWave();
        else
            UpdateStragglers(deltaTime);
    }

    private void SetTimedClearance(bool clearing)
    {
        IsClearingTimedWave = clearing;
        if (spawner != null)
            spawner.KeepHostilesForWaveClearance = clearing;
    }

    private void UpdateTimedSpawns(float deltaTime)
    {
        spawnTimer -= deltaTime;
        if (spawnTimer > 0f)
            return;

        // A late frame or a full wave never queues a burst for a later frame.
        spawnTimer = wave.SpawnInterval;
        int portalUnits = TrySpawnTimedPortal(wave.MaxAlive - spawner.OccupiedCount);
        if (portalUnits > 0 && rules.ordinaryPerSpecial <= 0)
        {
            // Count portal enemies against the same budget as regular arrivals.
            spawnTimer *= portalUnits;
            return;
        }

        int available = rules.TimedEdgeCapacity(wave.MaxAlive, elapsed, wave.Duration) - spawner.OccupiedCount;
        if (available <= 0)
        {
            spawner.RefreshTimedPressure();
            return;
        }

        EnemySpawnTable table = wave.SpawnTable;
        if (table == null)
            return;

        if (rules.ordinaryPerSpecial <= 0)
        {
            spawner.SpawnEdgePack(table.PickEntry(wave.Number), available);
            return;
        }

        EnemySpawnEntry entry = CanSpawnTimedSpecial ? table.PickTimedEntry(wave.Number, true) : null;
        entry ??= table.PickTimedEntry(wave.Number, false);
        if (entry != null)
            RecordTimedArrivals(entry.enemy, spawner.SpawnEdgePack(entry, entry.enemy.isSpecial ? 1 : available));
    }

    private int TrySpawnTimedPortal(int available)
    {
        if (elapsed < nextPortalAt)
            return 0;

        nextPortalAt = elapsed + rules.portalInterval;
        if (available <= 0 || rules.portalPrefab == null || spawner.HasActivePortal ||
            wave.Duration - elapsed <= rules.portalDelay)
            return 0;

        bool forced = forcedGroups.Count > 0;
        SpawnGroupConfig group = forced ? forcedGroups.Peek() : PickGroup();
        if (group == null)
            return 0;

        int maxMembers = Mathf.Min(available, rules.portalBatchSize);
        int count = rules.ordinaryPerSpecial <= 0
            ? spawner.SpawnTimedPortal(group, maxMembers)
            : spawner.SpawnTimedPortal(group, maxMembers, CanSpawnTimedSpecial ? 1 : 0, RecordTimedPortalArrival);
        if (count > 0 && forced)
            forcedGroups.Dequeue();
        return count;
    }

    private void RecordTimedPortalArrival(EnemyConfig enemy) => RecordTimedArrivals(enemy, 1);

    private void RecordTimedArrivals(EnemyConfig enemy, int count)
    {
        if (count <= 0)
            return;

        int requiredOrdinary = rules.ordinaryPerSpecial;
        if (enemy.isSpecial)
            ordinarySpawnCredit -= (long)requiredOrdinary * count;
        else
            // Carry the extra members of an edge pack without saving enough for two consecutive specials.
            ordinarySpawnCredit = Math.Min(ordinarySpawnCredit + count, 2L * requiredOrdinary - 1);
    }

    private void UpdateStragglers(float deltaTime)
    {
        int alive = spawner.AliveCount;
        bool spawnFinished = IsClearingTimedWave || spawnsStopped || spawned >= wave.EnemyCount || alive >= wave.MaxAlive;
        if (!spawnFinished || alive == 0 || (!IsClearingTimedWave && alive > MaxStragglers) || spawner.OccupiedCount != alive)
        {
            stragglerTimer = StragglerGraceSeconds;
            return;
        }

        stragglerTimer -= deltaTime;
        if (stragglerTimer > 0f)
            return;

        spawner.TryReturnStraggler();
        stragglerTimer = StragglerGraceSeconds;
    }

    private void UpdateSpawns(float deltaTime)
    {
        spawnTimer -= deltaTime;
        for (int i = 0; i < MaxSpawnsPerFrame && IsRunning && spawnTimer <= 0f; i++)
        {
            if (spawned >= wave.EnemyCount || spawner.OccupiedCount >= wave.MaxAlive || !TrySpawn())
            {
                // Time spent at capacity should not become a queue of spawns.
                spawnTimer = 0f;
                break;
            }

            spawnTimer += wave.SpawnInterval;
        }
    }

    private bool TrySpawn()
    {
        if (forcedGroups.Count > 0)
        {
            if (!TrySpawnGroup(forcedGroups.Peek()))
                return false;

            forcedGroups.Dequeue();
            return true;
        }

        if (Random.value < wave.GroupChance)
        {
            SpawnGroupConfig group = PickGroup();

            if (group != null && TrySpawnGroup(group))
                return true;
        }

        EnemyConfig enemy = wave.SpawnTable.Pick(wave.Number);
        spawner.Spawn(enemy);
        spawned++;
        return true;
    }

    private bool TrySpawnGroup(SpawnGroupConfig group)
    {
        int remaining = wave.EnemyCount - spawned;
        int available = wave.MaxAlive - spawner.OccupiedCount;

        if (group.TotalCount > remaining)
            return false;

        if (group.TotalCount > available)
            return false;

        spawned += spawner.Spawn(group);
        return true;
    }

    private SpawnGroupConfig PickGroup()
    {
        float total = 0f;

        foreach (SpawnGroupConfig group in wave.Groups)
            total += group.GetWeight(wave.Number);

        if (total <= 0f)
            return null;

        float roll = Random.value * total;

        foreach (SpawnGroupConfig group in wave.Groups)
        {
            roll -= group.GetWeight(wave.Number);

            if (roll <= 0f)
                return group;
        }

        return wave.Groups[wave.Groups.Length - 1];
    }

    private bool CanCompleteWave()
    {
        return elapsed >= wave.Duration
            && spawned >= wave.EnemyCount
            && spawner.OccupiedCount == 0;
    }

    private void CompleteWave()
    {
        IsRunning = false;
        SetTimedClearance(false);
        completedWaveNumber = wave.Number;
        BeginTransition(rules.interWaveDelay);
        WaveCompleted?.Invoke(wave);

        if (pickups.Length == 0)
            UpdateTransition(0f);
    }

    private void BeginTransition(float delay)
    {
        transitioning = true;
        transitionTimer = delay;
        pickupFlightTime = 0f;
        pickups = FindObjectsByType<AttractedPickup>(FindObjectsSortMode.None)
            .Where(pickup => pickup.BeginWaveSweep()).ToArray();
    }

    private void UpdateTransition(float deltaTime)
    {
        transitionTimer -= deltaTime;

        if ((pickups.Length > 0 && !UpdatePickupSweep(deltaTime)) || !transitioning)
            return;

        if (Time.timeScale <= 0f)
            return;

        if (goalCompletion != null)
        {
            Action complete = goalCompletion;
            goalCompletion = null;
            transitioning = false;
            IsCompleted = true;
            complete();
            return;
        }

        if (spawnsStopped)
        {
            transitioning = false;
            return;
        }

        if (RemainingWaves == 0)
        {
            transitioning = false;
            IsCompleted = true;
            Completed?.Invoke();
            return;
        }

        if (transitionTimer <= 0f)
            StartNextWave();
    }

    private bool UpdatePickupSweep(float deltaTime)
    {
        HeroActor hero = HeroActor.Instance;
        if (hero == null || hero.Health == null || hero.IsDead)
        {
            Stop();
            return false;
        }

        pickupFlightTime += deltaTime;
        float progress = Mathf.Clamp01(pickupFlightTime / PickupFlightSeconds);
        float eased = 1f - (1f - progress) * (1f - progress);
        foreach (AttractedPickup pickup in pickups)
            if (pickup != null)
                pickup.FollowWaveSweep(hero.Origin.position, eased);
        if (progress < 1f)
            return false;

        // A collected XP orb can pause gameplay to offer an upgrade. Finish
        // crediting the sweep in the same frame before that pause takes effect.
        AttractedPickup[] arrived = pickups;
        pickups = Array.Empty<AttractedPickup>();
        foreach (AttractedPickup pickup in arrived)
            if (pickup != null)
                pickup.FinishWaveSweep(hero);
        return true;
    }

    private void StartNextWave()
    {
        transitioning = false;
        SetTimedClearance(false);
        waveNumber++;
        wave = generator.Create(waveNumber, rules);
        elapsed = 0f;
        spawned = 0;
        ordinarySpawnCredit = 0;
        spawnTimer = wave.SurviveByTime ? wave.SpawnInterval : 0f;
        nextPortalAt = rules.portalInterval > 0f ? rules.portalInterval : float.PositiveInfinity;
        stragglerTimer = StragglerGraceSeconds;
        forcedGroups.Clear();

        foreach (SpawnGroupConfig group in wave.ForcedGroups)
            forcedGroups.Enqueue(group);

        IsRunning = true;
        WaveStarted?.Invoke(wave);
    }
}
