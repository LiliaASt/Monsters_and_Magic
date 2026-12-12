using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemyActor : MonoBehaviour, IAttackSource, IUnitSummoner, ICombatBody
{
    internal const float CorpseHoldSeconds = 2f;
    internal const float CorpseFadeSeconds = .65f;

    private static readonly Dictionary<EnemyMovement, int> nextApproachPattern = new();

    [SerializeField] private EnemySet enemies;
    [SerializeField] private WorldHealthBarController healthBar;
    [SerializeField] private DamagePopupPresenter damagePopups;
    [SerializeField] private float separationRadius = 0.9f;
    [SerializeField] private float despawnDistance = 32f;
    [SerializeField] private XPOrb orbPrefab;

    public EnemyConfig Config { get; private set; }
    internal EnemySpawner Spawner { get; private set; }
    internal float SprintStaggerFraction { get; private set; }
    EnemySpawner IUnitSummoner.Spawner => Spawner;
    CombatBody ICombatBody.Body => combatBody;
    public bool IsDead => enemy == null || enemy.Health.IsDead;
    internal bool IsFlanking => steering != null && steering.IsFlanking;
    internal bool IsUsingMovementAbility => attacks.MovementVelocity.HasValue;
    internal bool IsWithdrawing => steering != null && steering.IsWithdrawing;
    internal Vector2 FlankDestination => steering.FlankDestination;
    public Health Health => enemy?.Health;
    public IReadOnlyList<AttackInstance> Attacks => enemy.Attacks;
    internal SpriteRenderer VisualSprite { get; private set; }
    internal GameObject SummonMarker { get; private set; }
    public CombatTeam Team { get; private set; } = CombatTeam.Enemy;
    public Transform Origin => transform;
    public Transform TargetOrigin => HasTarget ? targetBody.transform : null;
    public Health TargetHealth => HasTarget ? target.Health : null;
    public float DistanceToTarget => TargetOrigin == null
        ? float.MaxValue : Vector2.Distance(Origin.position, TargetOrigin.position);

    public event Action<EnemyActor> Died;
    internal event Action<EnemyActor> Despawned;

    private Enemy enemy;
    private Rigidbody2D rb;
    private CombatBody combatBody;
    private HeroActor hero;
    private Rigidbody2D heroBody;
    private IAttackSource target;
    private Rigidbody2D targetBody;
    private StatusEffectKind preferredTargetStatus;
    private float preferredTargetRadiusSquared;
    private Vector2 lastTargetPosition;
    private SpriteFlipper spriteFlipper;
    private EnemySpriteAnimation spriteAnimation;
    private Action<AttackInstance> onAttackStarted;
    private EnemySteering steering;
    private SpriteRenderer corpseShadow;
    private float corpseShadowAlpha;
    private float corpseTimeRemaining;
    private Color idleTint;
    private bool skipNextActionTick;
    private EnemyAttackWarning attackWarning;
    private readonly AttackLoadout attacks = new();
    private StatusEffectSystem statusEffects;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        combatBody = new CombatBody(rb, GetComponent<Collider2D>());
        spriteFlipper = GetComponent<SpriteFlipper>();
        spriteAnimation = GetComponent<EnemySpriteAnimation>();
        if (spriteAnimation != null)
            onAttackStarted = HandleAttackStarted;
    }

    private bool HasTarget => IsTargetable(targetBody) && target?.Health is { IsDead: false };

    public void Initialize(EnemyConfig config, HeroActor hero, Camera gameplayCamera = null,
        EnemySpawner spawner = null, CombatTeam team = CombatTeam.Enemy,
        (StatusEffectKind Kind, float Radius) targetPreference = default)
    {
        Config = config;
        this.hero = hero;
        Team = team;
        Spawner = spawner;
        enemy = new Enemy(config);
        heroBody = hero != null ? hero.GetComponent<Rigidbody2D>() : null;
        preferredTargetStatus = targetPreference.Kind;
        preferredTargetRadiusSquared = targetPreference.Radius * targetPreference.Radius;
        SelectTarget();
        bool startsRight = (GetInstanceID() / 2 & 1) == 0;
        bool weaveApproach = false;
        if (config.movement is EnemyMovement.ArcApproach or EnemyMovement.SkitterApproach ||
            config.approachFlankWidth > 0f)
        {
            nextApproachPattern.TryGetValue(config.movement, out int pattern);
            nextApproachPattern[config.movement] = (pattern + 1) % 4;
            startsRight = (pattern & 1) == 0;
            weaveApproach = (pattern & 2) != 0;
        }
        SprintStaggerFraction = ((startsRight ? 0 : 1) + (weaveApproach ? 2 : 0)) / 3f;
        bool hasEquippedCharge = false;
        foreach (AttackInstance instance in enemy.Attacks)
        {
            attacks.Add(this, instance);
            hasEquippedCharge |= (config.movement, instance.Definition) is
                (EnemyMovement.ChargeHero, MovementAttackDefinition { motion: MovementAttackMode.LeadingCharge }) or
                (EnemyMovement.SprintAlongHeading, MovementAttackDefinition { motion: MovementAttackMode.FixedSprint });
        }
        steering = new EnemySteering(config, enemy.MoveSpeed, startsRight, weaveApproach, gameplayCamera, !hasEquippedCharge);

        enemy.Health.Died += HandleDied;
        enemy.Health.Statuses.StunTriggered += HandleStun;

        enemies.Add(this);
        VisualSprite = ActorVisual.FindSprite(transform);
        spriteAnimation?.Bind(rb, VisualSprite);
        if (VisualSprite != null)
            idleTint = VisualSprite.color;
        healthBar.BindAboveSprite(enemy.Health, VisualSprite);

        if (damagePopups != null)
            damagePopups.Bind(enemy.Health);
    }

    internal void BindStatusEffects(StatusEffectSystem system)
    {
        statusEffects?.Untrack(Health);
        statusEffects = system;
        statusEffects?.Track(Health);
    }

    internal void SetSummonGrowth(SummonGrowth growth) => enemy.SetSummonGrowth(growth);

    internal void ShowSummonMarker()
    {
        if (SummonMarker == null)
            SummonMarker = SummonedAllyMarker.Attach(transform, GetComponent<Collider2D>());
    }

    private void OnDestroy()
    {
        statusEffects?.Untrack(Health);
        if (enemy != null)
        {
            enemies.Remove(this);
            Health.Died -= HandleDied;
            Health.Statuses.StunTriggered -= HandleStun;
        }
        attackWarning?.Dispose();
    }

    private void OnDisable()
    {
        CancelCast();
        combatBody.Stop();
    }

    internal void CancelCast()
    {
        attacks.CancelWindup();
        spriteAnimation?.CancelAttack();
        steering?.InterruptMovement();
        attackWarning?.Hide();
    }

    private void HandleStun(ActiveStatusEffect effect)
    {
        // A short pulse can start and expire between two physics steps.
        skipNextActionTick = true;
        CancelCast();
        rb.linearVelocity = Vector2.zero;
    }

    private void HandleAttackStarted(AttackInstance _)
    {
        if (attacks.IsWindingUp)
            spriteAnimation.StartAttack();
    }

    private void FixedUpdate()
    {
        if (IsDead)
            return;

        enemy.RefreshSummonGrowth();
        bool actionBlocked = skipNextActionTick || Health.Statuses.IsStunned;
        skipNextActionTick = false;

        bool wasWindingUp = attacks.IsWindingUp;
        if (!actionBlocked && !wasWindingUp && (!steering.HasCommittedMovement || !HasTarget))
            SelectTarget();

        bool canAttack = !actionBlocked && spriteAnimation?.IsRecovering != true && (steering.CanAttack || wasWindingUp);
        attacks.Tick(onAttackStarted, actionsAllowed: canAttack, passiveActionsAllowed: !actionBlocked,
            movementAllowed: !steering.HasCommittedMovement);
        if (canAttack && wasWindingUp && !attacks.IsWindingUp)
            spriteAnimation?.ReleaseAttack();

        if (actionBlocked)
        {
            attackWarning?.Hide();
            combatBody.Move(Vector2.zero);
            return;
        }

        if (attacks.IsWindingUp)
            spriteFlipper?.Face(attacks.AimDirection.x);

        float speedMultiplier = Health.Statuses.MovementSpeedMultiplier;
        if (attacks.MovementVelocity is Vector2 movement)
        {
            PresentAttackWarning();
            combatBody.Move(movement * speedMultiplier, allowSliding: false);
            return;
        }

        bool hasTarget = HasTarget;
        Vector2? toAlly = Config.movement == EnemyMovement.SupportAllies ? FindAllyToSupport() : null;
        if (Config.movement == EnemyMovement.Stationary || attacks.IsWindingUp ||
            spriteAnimation?.IsRecovering == true || (!hasTarget && !toAlly.HasValue && !steering.HasCommittedMovement))
        {
            steering.InterruptMovement();
            PresentAttackWarning();
            combatBody.Move(Vector2.zero);
            return;
        }

        if (hasTarget)
            lastTargetPosition = targetBody.position;

        Vector2 targetVelocity = hasTarget ? targetBody.linearVelocity : Vector2.zero;
        Vector2 velocity = steering.GetVelocity(rb.position, lastTargetPosition, targetVelocity, toAlly,
            Time.fixedDeltaTime, speedMultiplier);
        if (steering.CanSeparate)
            velocity += Separate();

        if (steering.IsAiming)
            spriteFlipper?.Face(steering.ChargeDirection.x);
        PresentAttackWarning();
        combatBody.Move(velocity * speedMultiplier, allowSliding: !steering.HasCommittedMovement);
    }

    private void PresentAttackWarning()
    {
        if (Team != CombatTeam.Enemy ||
            !(attacks.TryGetWindupTelegraph(out AttackTelegraph telegraph) ||
              steering.TryGetWindupTelegraph(rb.position, Health.Statuses.MovementSpeedMultiplier, out telegraph)))
        {
            attackWarning?.Hide();
            return;
        }

        if (attackWarning == null)
        {
            Material material = GameCatalog.Load()?.presentation?.enemyAttackWarningMaterial;
            if (material == null)
                return;

            attackWarning = new EnemyAttackWarning(material);
        }
        attackWarning.Show(telegraph);
    }

    private void SelectTarget()
    {
        target = null;
        targetBody = null;
        float bestDistance = float.MaxValue;
        bool bestIsPreferred = false;

        if (IsTargetable(heroBody) && hero != null && hero.Team != Team &&
            hero.Health is { IsDead: false })
            Consider(hero, heroBody);

        IReadOnlyList<EnemyActor> opponents = enemies.OpponentsOf(Team);
        for (int i = 0; i < opponents.Count; i++)
        {
            EnemyActor opponent = opponents[i];
            if (opponent == null || opponent.IsDead || !IsTargetable(opponent.rb))
                continue;

            Consider(opponent, opponent.rb);
        }

        void Consider(IAttackSource candidate, Rigidbody2D body)
        {
            float distance = (body.position - rb.position).sqrMagnitude;
            bool isPreferred = preferredTargetRadiusSquared > 0f && distance <= preferredTargetRadiusSquared &&
                candidate.Health.Statuses.HasActive(preferredTargetStatus);
            if (bestIsPreferred != isPreferred ? bestIsPreferred : distance >= bestDistance)
                return;

            target = candidate;
            targetBody = body;
            bestDistance = distance;
            bestIsPreferred = isPreferred;
        }
    }

    private static bool IsTargetable(Rigidbody2D body) =>
        body != null && body.simulated && body.gameObject.activeInHierarchy;

    private Vector2? FindAllyToSupport()
    {
        Vector2? bestOffset = null;
        float bestDistance = float.MaxValue;
        bool bestWounded = false;
        if (IsTargetable(heroBody) && hero != null && hero.Team == Team &&
            hero.Health is { IsDead: false } heroHealth)
            Consider(heroBody, heroHealth);

        IReadOnlyList<EnemyActor> allies = enemies.OnTeam(Team);
        for (int i = 0; i < allies.Count; i++)
        {
            EnemyActor ally = allies[i];
            if (ally == null || ally == this || ally.IsDead || !ally.isActiveAndEnabled)
                continue;

            Consider(ally.rb, ally.Health);
        }

        return bestOffset;

        void Consider(Rigidbody2D allyBody, Health allyHealth)
        {
            Vector2 offset = allyBody.position - rb.position;
            float distance = offset.sqrMagnitude;
            bool wounded = allyHealth.Current < allyHealth.Max;
            if (bestOffset.HasValue && (bestWounded != wounded ? bestWounded : distance >= bestDistance))
                return;

            bestOffset = offset;
            bestDistance = distance;
            bestWounded = wounded;
        }
    }

    private void Update()
    {
        if (IsDead)
        {
            if (enemy != null)
                UpdateCorpse();
            return;
        }

        Health.Tick(Time.deltaTime);
        if (heroBody == null || IsFlanking || IsUsingMovementAbility ||
            (Team == CombatTeam.Enemy && Spawner != null && Spawner.KeepHostilesForWaveClearance))
            return;

        if ((heroBody.position - rb.position).sqrMagnitude > despawnDistance * despawnDistance)
            Despawn();
    }

    internal void Despawn()
    {
        if (!isActiveAndEnabled || IsDead)
            return;

        enabled = false;
        rb.simulated = false;
        BindStatusEffects(null);
        enemies.Remove(this);
        Despawned?.Invoke(this);
        Destroy(gameObject);
    }

    private Vector2 Separate()
    {
        Vector2 separation = Vector2.zero;
        Vector2 position = rb.position;
        float radiusSquared = separationRadius * separationRadius;

        IReadOnlyList<EnemyActor> allies = enemies.OnTeam(Team);
        for (int i = 0; i < allies.Count; i++)
        {
            EnemyActor other = allies[i];
            if (other == null || other == this || other.combatBody.IsPhasing)
                continue;

            Vector2 toOther = other.rb.position - position;
            float distanceSquared = toOther.sqrMagnitude;

            if (distanceSquared >= radiusSquared || distanceSquared <= 0f)
                continue;

            float distance = Mathf.Sqrt(distanceSquared);
            separation -= toOther / distance * (separationRadius - distance);
        }

        return separation;
    }

    private void HandleDied()
    {
        CancelCast();
        combatBody.Stop();
        rb.simulated = false;
        BindStatusEffects(null);
        healthBar.gameObject.SetActive(false);
        if (SummonMarker != null)
            SummonMarker.SetActive(false);

        float animationDuration = spriteAnimation != null ? spriteAnimation.PlayDeath() : 0f;
        if (animationDuration > 0f)
        {
            corpseTimeRemaining = animationDuration + CorpseHoldSeconds + CorpseFadeSeconds;
            Transform shadow = transform.Find("ShadowBlob");
            if (shadow != null && shadow.TryGetComponent(out SpriteRenderer shadowSprite) && shadowSprite != VisualSprite)
            {
                corpseShadow = shadowSprite;
                corpseShadowAlpha = shadowSprite.color.a;
            }
        }

        if (Config.deathEffect != null)
            VfxEffect.Spawn(Config.deathEffect, transform.position);

        DropExperience();

        Died?.Invoke(this);
        enemies.Remove(this);
        if (animationDuration <= 0f)
            Destroy(gameObject);
    }

    private void DropExperience()
    {
        int count = enemy.ExperienceOrbCount;
        if (Team != CombatTeam.Enemy || orbPrefab == null || count == 0)
            return;

        int each = enemy.ExperienceReward / count;
        int remainder = enemy.ExperienceReward % count;
        Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
        float force = UnityEngine.Random.Range(1.5f, 3.5f);
        Quaternion turn = Quaternion.Euler(0f, 0f, 360f / count);

        for (int i = 0; i < count; i++)
        {
            XPOrb orb = Instantiate(orbPrefab, transform.position, Quaternion.identity);
            orb.Initialize(each + (i < remainder ? 1 : 0));
            orb.Scatter(direction, force);
            direction = turn * direction;
        }
    }

    private void UpdateCorpse()
    {
        corpseTimeRemaining -= Time.deltaTime;
        if (corpseTimeRemaining > CorpseFadeSeconds)
            return;

        if (corpseTimeRemaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float opacity = Mathf.SmoothStep(0f, 1f, corpseTimeRemaining / CorpseFadeSeconds);
        if (VisualSprite != null)
            SetAlpha(VisualSprite, idleTint.a * opacity);
        if (corpseShadow != null)
            SetAlpha(corpseShadow, corpseShadowAlpha * opacity);
    }

    private static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        Color tint = renderer.color;
        tint.a = alpha;
        renderer.color = tint;
    }
}
