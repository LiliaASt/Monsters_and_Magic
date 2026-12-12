using UnityEngine;

internal interface IMovementAttack : IWindupAttack
{
    Vector2? MovementVelocity { get; }
}

internal sealed class MovementAttack : IMovementAttack, IAttackTelegraph
{
    private readonly MovementAttackDefinition definition;
    private IAttackSource source;
    private AttackInstance attack;
    private Rigidbody2D body;
    private CombatBody combatBody;
    private ChargeMotion charge;
    private FlankMotion flank;
    private Vector2 lastTargetPosition;
    private Vector2 velocity;
    private RamVisual ramVisual;
    private RamImpact ram;
    private RushSpriteVisual rushSprite;
    private float? enemySprintStagger;

    public bool IsWindingUp => charge?.IsReady == false || flank?.IsActive == true;
    public Vector2 AimDirection => charge?.Direction ?? velocity.normalized;
    public Vector2? MovementVelocity => charge?.IsRushing == true || flank?.IsActive == true ? velocity : null;
    private Vector2 Position => body != null ? body.position : source.Origin.position;

    public MovementAttack(MovementAttackDefinition definition) => this.definition = definition;

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
        body = source.Origin.GetComponent<Rigidbody2D>();
        combatBody = (source as ICombatBody)?.Body;
        if (definition.motion == MovementAttackMode.OffscreenFlank)
            flank = new FlankMotion(definition.sidestep);
        else
            charge = new ChargeMotion(definition.charge, definition.motion == MovementAttackMode.FixedSprint);
        bool isRam = definition.motion == MovementAttackMode.LeadingCharge;
        if (isRam || definition.motion == MovementAttackMode.FixedSprint && definition.knockbackSpeed > 0f)
            ram = new RamImpact(source, attack, definition.knockbackSpeed, isRam);
        if (definition.motion == MovementAttackMode.FixedSprint && source is EnemyActor enemy)
        {
            enemySprintStagger = definition.charge.cooldownStagger * enemy.SprintStaggerFraction;
            attack.StartCooldown(enemySprintStagger.Value);
        }
    }

    public bool Tick()
    {
        float deltaTime = Time.deltaTime;
        attack.TickCooldown(deltaTime);
        float speedMultiplier = source.Health.Statuses.MovementSpeedMultiplier;
        if (source.Health.IsDead || source.Health.Statuses.IsStunned || speedMultiplier <= 0f)
        {
            CancelWindup();
            return false;
        }

        Vector2 position = Position;
        if (IsWindingUp)
        {
            Advance(position, deltaTime, speedMultiplier);
            return false;
        }

        if (!attack.CanCast(source) || source.TargetOrigin == null)
            return false;

        Transform target = source.TargetOrigin;
        Rigidbody2D targetBody = target.GetComponent<Rigidbody2D>();
        lastTargetPosition = targetBody != null ? targetBody.position : target.position;
        float range = attack.Stats.range;
        if (!(range > 0f) || !float.IsFinite(range))
            return false;

        if (flank != null)
        {
            if ((lastTargetPosition - position).sqrMagnitude > range * range ||
                !flank.TryStart(position, lastTargetPosition, Camera.main))
                return false;

            Advance(position, deltaTime, speedMultiplier);
        }
        else
        {
            Vector2 targetVelocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
            if (!charge.TryStart(position, lastTargetPosition, targetVelocity, range))
                return false;
        }

        if (!enemySprintStagger.HasValue)
            attack.StartCooldown(attack.Stats.cooldown);
        // Movement has its own presentation and does not play an actor's spell-cast clip.
        return false;
    }

    public void CancelWindup()
    {
        if (charge?.IsCommitted == true)
            StartEnemySprintCooldown();
        charge?.Reset();
        flank?.Reset();
        velocity = Vector2.zero;
        StopRush();
    }

    public bool TryGetWindupTelegraph(out AttackTelegraph telegraph)
    {
        if (charge != null)
            return charge.TryGetWindupTelegraph(Position, source.Health.Statuses.MovementSpeedMultiplier, out telegraph);

        telegraph = default;
        return false;
    }

    private void Advance(Vector2 position, float seconds, float speedMultiplier)
    {
        if (flank != null)
        {
            if (source.TargetOrigin != null)
                lastTargetPosition = source.TargetOrigin.position;
            flank.Advance(position, lastTargetPosition, seconds, out velocity);
            return;
        }

        bool wasRecovering = charge.IsRecovering;
        charge.Advance(position, seconds, speedMultiplier, out velocity);
        if (!wasRecovering && charge.IsRecovering)
            StartEnemySprintCooldown();

        if (!charge.IsRushing)
        {
            StopRush();
            return;
        }

        if (definition.passThroughCreatures && combatBody != null)
            combatBody.IsPhasing = true;
        if (definition.rushSpriteMaterial != null)
        {
            rushSprite ??= RushSpriteVisual.Create(source.Origin, definition.rushSpriteMaterial);
            rushSprite?.Show(charge.Direction);
        }

        ram?.Rush(velocity * speedMultiplier, seconds);
        if (ram != null && definition.accelerationMaterial != null)
        {
            ramVisual ??= new RamVisual(definition.accelerationMaterial);
            ramVisual.ShowRush(source.Origin, charge.Direction);
        }
    }

    private void StartEnemySprintCooldown()
    {
        if (enemySprintStagger is float stagger)
            attack.StartCooldown(attack.Stats.cooldown + stagger);
    }

    private void StopRush()
    {
        if (definition.passThroughCreatures && combatBody != null)
            combatBody.IsPhasing = false;
        rushSprite?.Hide();
        ram?.Stop();
        ramVisual?.Dispose();
        ramVisual = null;
    }
}
