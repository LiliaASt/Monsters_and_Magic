using UnityEngine;

[CreateAssetMenu(fileName = "SlashAttack", menuName = "Monsters and Magic/Attacks/Sword Slash")]
public sealed class SlashAttackDefinition : AttackDefinition
{
    [Range(5f, 180f)] public float arcDegrees = 110f;
    public LayerMask targetLayers = ~0;
    public GameObject castEffect;
    [Tooltip("Talent that replaces the forward fan with a piercing thrust.")]
    public string thrustTalentId;
    [Range(.1f, .6f)] public float thrustHalfWidth = .3f;
    [Min(1f)] public float thrustDamageMultiplier = 1.3f;

    public override IAttack Create()
    {
        return new SlashAttack(this);
    }

    internal RunTalent GetThrustTalent()
    {
        if (string.IsNullOrEmpty(thrustTalentId) || talents == null)
            return null;

        return System.Array.Find(talents, talent => talent != null && talent.id == thrustTalentId);
    }
}
