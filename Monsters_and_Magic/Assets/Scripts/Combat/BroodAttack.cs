using UnityEngine;

internal sealed class BroodAttack : IPassiveAttack
{
    private static readonly Vector2[] EggDirections = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };

    private readonly BroodAttackDefinition definition;
    private IUnitSummoner summoner;
    private IAttackSource source;
    private AttackInstance attack;
    private SummonGrowth growth;
    private int nextEggDirection;

    public BroodAttack(BroodAttackDefinition definition) => this.definition = definition;

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
        summoner = source as IUnitSummoner;
        growth = new SummonGrowth(attack.Talents, definition);
        float delay = definition.firstLayDelay;
        if (float.IsFinite(delay) && delay >= 0f)
            attack.StartCooldown(delay);
        else
            StartTimer();
    }

    public bool Tick()
    {
        attack.TickCooldown(Time.deltaTime);
        EnemySpawner spawner = summoner?.Spawner;
        if (spawner == null || !attack.CanStartCast(source))
            return false;

        Vector2 offset = (Vector2)source.Origin.TransformDirection(EggDirections[nextEggDirection]) * definition.eggOffset;
        Vector2 position = (Vector2)source.Origin.position + offset;
        float hatchSpeed = 1f + attack.Talents.Get(TalentEffect.BroodHatchSpeed, definition);
        float preferredTargetRadius = attack.Talents.Get(TalentEffect.BroodPreferImmobilized, definition);
        int hatchCount = definition.hatchCount + Mathf.RoundToInt(attack.Talents.Get(TalentEffect.BroodHatchlingCount, definition));
        int baseCapacity = definition.friendlySummonCapacity > 0
            ? definition.friendlySummonCapacity : EnemySpawner.DefaultFriendlySummonCapacity;
        int capacity = baseCapacity + Mathf.RoundToInt(attack.Talents.Get(TalentEffect.BroodSummonCapacity, definition));
        float hatchWebRadius = definition.hatchStatus != null
            ? attack.Talents.Get(TalentEffect.BroodHatchWeb, definition) : 0f;
        EnemyActor egg = spawner.TrySpawnHatchery(definition.egg, definition.hatchling, source.Team, position,
            hatchCount, definition.hatchSeconds / hatchSpeed,
            targetPreference: (StatusEffectKind.Immobilized, preferredTargetRadius),
            hatchAreaEffect: (new AttackImpact(definition.hatchStatus), hatchWebRadius),
            friendlyCapacity: capacity, growth: growth);
        if (egg != null)
        {
            nextEggDirection = (nextEggDirection + 1) % EggDirections.Length;
            StartTimer();
        }

        return false;
    }

    private void StartTimer() => attack.StartCooldown(Mathf.Max(.1f, attack.Stats.cooldown));
}
