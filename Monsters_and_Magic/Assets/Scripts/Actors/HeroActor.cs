using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(Rigidbody2D))]
public class HeroActor : MonoBehaviour, IAttackSource, IUnitSummoner, ICombatBody
{
    public static HeroActor Instance { get; private set; }

    [SerializeField] private Vector2Channel move;
    [SerializeField] private EnemySet enemies;
    [SerializeField] private GameObject damageEffect;

    public Hero Hero { get; private set; }
    public Health Health { get; private set; }
    public float MoveSpeed => Hero.MoveSpeed * (1f + run.GetStatBonus(RunStat.MoveSpeed));
    public CombatTeam Team => CombatTeam.Player;
    public bool IsDead => Health.IsDead;
    public Transform Origin => transform;
    public Transform TargetOrigin => target != null && !target.IsDead ? target.transform : null;
    public Health TargetHealth => target != null && !target.IsDead ? target.Health : null;
    public float DistanceToTarget => TargetOrigin == null
        ? float.MaxValue
        : Vector2.Distance(Origin.position, TargetOrigin.position);

    public event System.Action Attacked;

    private readonly AttackLoadout attacks = new();
    private Rigidbody2D rb;
    private CombatBody combatBody;
    private HeroAnimationPresenter animationPresenter;
    private System.Action<AttackInstance> onAttackStarted;
    private SpriteRenderer visualSprite;
    private InputAction moveAction;
    private Run run;
    private EnemySpawner spawner;
    private StatusEffectSystem statusEffects;
    private Camera gameplayCamera;
    private Vector2 touchDirection;
    private Vector2 direction;
    private EnemyActor target;

    internal bool IsLocomotionRequested => isActiveAndEnabled && Health != null && !Health.IsDead &&
        !Health.Statuses.IsStunned && Health.Statuses.MovementSpeedMultiplier > 0f &&
        (attacks.MovementVelocity ?? direction).sqrMagnitude > .001f;

    EnemySpawner IUnitSummoner.Spawner => spawner;
    CombatBody ICombatBody.Body => combatBody;

    private void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        combatBody = new CombatBody(rb, GetComponent<Collider2D>());
        animationPresenter = GetComponent<HeroAnimationPresenter>();
        onAttackStarted = HandleAttackStarted;

        // Physics moves the body at FixedUpdate rate (50 Hz) while rendering
        // runs faster; without interpolation the sprite stutters between
        // physics steps.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        moveAction = GetComponent<PlayerInput>().actions["Move"];
        gameplayCamera = Camera.main;
        visualSprite = ActorVisual.FindSprite(transform);
    }

    public void Initialize(Hero hero, Run run, EnemySpawner spawner = null)
    {
        Hero = hero;
        this.run = run;
        this.spawner = spawner;
        float maxHealth = RunMaxHealth;
        Health = new Health(maxHealth, RunRegeneration(maxHealth), hero.Config.hitProtectionSeconds, RunArmor);

        foreach (AttackInstance attack in run.Attacks)
            AddAttack(attack);

        run.AttackAdded += AddAttack;
        run.StatUpgraded += ApplyRunStat;

        Health.Damaged += HandleHeroDamaged;
        Health.Statuses.StunTriggered += HandleStun;
    }

    internal void BindStatusEffects(StatusEffectSystem system)
    {
        statusEffects?.Untrack(Health);
        statusEffects = system;
        statusEffects?.Track(Health);
    }

    private float RunMaxHealth => Hero.MaxHealth * (1f + run.GetStatBonus(RunStat.MaxHealth));
    private float RunArmor => Hero.Armor + run.GetStatBonus(RunStat.Armor);

    private float RunRegeneration(float maxHealth) =>
        Hero.RegenPerSec + maxHealth * run.GetStatBonus(RunStat.Regeneration);

    private void ApplyRunStat(RunStat stat)
    {
        switch (stat)
        {
            case RunStat.MaxHealth:
                float previousMax = Health.Max;
                Health.SetMax(RunMaxHealth, refill: false);
                Health.SetRegen(RunRegeneration(Health.Max));
                Health.Restore(Health.Max - previousMax);
                break;
            case RunStat.Regeneration:
                Health.SetRegen(RunRegeneration(Health.Max));
                break;
            case RunStat.Armor:
                Health.SetArmor(RunArmor);
                break;
        }
    }

    private void AddAttack(AttackInstance instance)
    {
        attacks.Add(this, instance);
    }

    private void OnEnable()
    {
        move.Subscribe(HandleTouch);
    }

    private void OnDisable()
    {
        move.Unsubscribe(HandleTouch);
        CancelCast();
        combatBody.Stop();
    }

    private void OnDestroy()
    {
        statusEffects?.Untrack(Health);
        if (run != null)
        {
            run.AttackAdded -= AddAttack;
            run.StatUpgraded -= ApplyRunStat;
        }

        if (Health != null)
        {
            Health.Damaged -= HandleHeroDamaged;
            Health.Statuses.StunTriggered -= HandleStun;
        }
    }

    public event System.Action<int> XpCollected;


    public void GainXP(int amount)
    {
        XpCollected?.Invoke(amount);
    }

    private void FixedUpdate()
    {
        if (Health.IsDead)
        {
            CancelCast();
            combatBody.Stop();
            return;
        }

        Vector2 movement = Vector2.zero;
        if (!Health.Statuses.IsStunned)
        {
            Vector2 keyboard = moveAction.ReadValue<Vector2>();
            Vector2 input = touchDirection.sqrMagnitude > 0f ? touchDirection : keyboard;

            direction = Vector2.ClampMagnitude(input, 1f);
            movement = direction * MoveSpeed;
            if (!attacks.IsWindingUp)
                target = FindNearestEnemy();
        }

        attacks.Tick(onAttackStarted);
        Vector2? forcedMovement = attacks.MovementVelocity;
        combatBody.Move((forcedMovement ?? movement) * Health.Statuses.MovementSpeedMultiplier,
            allowSliding: !forcedMovement.HasValue);
    }

    private void HandleAttackStarted(AttackInstance attack)
    {
        animationPresenter?.PlayAttack(attack.Stats.cooldown);
        Attacked?.Invoke();
    }

    internal void CancelCast()
    {
        bool wasPreparing = attacks.IsWindingUp;
        attacks.CancelWindup();
        if (wasPreparing)
            animationPresenter?.CancelSpell();
    }

    private void HandleStun(ActiveStatusEffect _)
    {
        CancelCast();
        rb.linearVelocity = Vector2.zero;
    }

    private EnemyActor FindNearestEnemy()
    {
        // Pick randomly among the three closest enemies in range so
        // simultaneous attacks spread across the crowd instead of every
        // projectile chasing the same unlucky target.
        List<EnemyActor> candidates = new List<EnemyActor>();
        float targetRadius = 15f;

        // Target anything visible on screen regardless of device: the
        // radius comes from the camera frustum (aspect included), so wide
        // and narrow screens behave the same.
        if (gameplayCamera != null && gameplayCamera.orthographic)
        {
            float halfHeight = gameplayCamera.orthographicSize;
            float halfWidth = halfHeight * gameplayCamera.aspect;
            targetRadius = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + 2f;
        }

        foreach (EnemyActor enemy in enemies.OpponentsOf(Team))
        {
            if (enemy == null || enemy.IsDead)
                continue;

            float distance = Vector2.Distance(transform.position, enemy.transform.position);

            if (distance > targetRadius)
                continue;

            candidates.Add(enemy);
        }

        if (candidates.Count == 0)
            return null;

        candidates.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
                .CompareTo(Vector2.Distance(transform.position, b.transform.position)));

        int take = Mathf.Min(candidates.Count, 3);
        return candidates[Random.Range(0, take)];
    }

    private void HandleHeroDamaged(float _)
    {
        if (damageEffect == null)
            return;

        Vector3 position = visualSprite != null
            ? visualSprite.transform.TransformPoint(0f, visualSprite.localBounds.center.y, 0f)
            : transform.position;

        VfxEffect.Spawn(damageEffect, position);
    }

    private void HandleTouch(Vector2 value)
    {
        touchDirection = value;
    }
}
