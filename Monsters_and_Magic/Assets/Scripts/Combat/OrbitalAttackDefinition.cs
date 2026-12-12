using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "OrbitalAttack", menuName = "Monsters and Magic/Attacks/Orbital")]
public sealed class OrbitalAttackDefinition : AttackDefinition
{
    [SerializeField, Min(1)] private int count = 3;
    [Tooltip("Signed degrees per second on the XY combat plane.")]
    [SerializeField] private float angularSpeed = 120f;
    [Tooltip("Contact radius around each object in world units. Rank Range sets the orbit radius.")]
    [SerializeField, Min(0.01f)] private float contactRadius = 0.35f;
    [Tooltip("Length of the contact segment along the orbit tangent, in world units. Zero uses a circle.")]
    [SerializeField, Min(0f)] private float contactSpan;
    [Tooltip("Visual-only prefab for each object. Rank Cooldown sets the interval between hits on the same target.")]
    [SerializeField] private GameObject visualPrefab;
    [Tooltip("Lays the visual on the combat plane with its local Y axis along the direction of travel.")]
    [SerializeField] private bool alignVisualWithOrbit;

    internal int Count => count;
    internal float AngularSpeed => angularSpeed;
    internal float ContactRadius => contactRadius;
    internal float ContactSpan => contactSpan;
    internal GameObject VisualPrefab => visualPrefab;
    internal bool AlignVisualWithOrbit => alignVisualWithOrbit;

    internal int GetCount(AttackInstance attack) => Mathf.Max(1, count +
        Mathf.RoundToInt(attack.Talents.Get(TalentEffect.OrbitalCount, this)));

    internal float GetRadius(AttackInstance attack) => attack.Stats.range *
        (1f + attack.Talents.Get(TalentEffect.OrbitalRadius, this));

    public override IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        yield return (AttackMetric.ContactDamage, stats.damage);
        yield return (AttackMetric.HitInterval, stats.cooldown);
    }

    public override IAttack Create()
    {
        return new OrbitalAttack(this);
    }

    private sealed class OrbitalAttack : IAttack
    {
        private readonly OrbitalAttackDefinition definition;

        public OrbitalAttack(OrbitalAttackDefinition definition)
        {
            this.definition = definition;
        }

        public void Initialize(IAttackSource source, AttackInstance attack)
        {
            if (source.Origin == null || source.Health.IsDead || definition.VisualPrefab == null || definition.Count <= 0)
                return;

            var orbit = new GameObject($"Orbitals ({definition.id})");
            orbit.transform.SetParent(source.Origin, false);
            orbit.AddComponent<OrbitalRing>().Initialize(source, attack, definition);
        }

        // The persistent ring runs independently of the caster's active attack animations.
        public bool Tick() => false;
    }
}
