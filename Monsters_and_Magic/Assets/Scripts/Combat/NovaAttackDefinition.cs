using UnityEngine;

[CreateAssetMenu(fileName = "NovaAttack", menuName = "Monsters and Magic/Attacks/Nova")]
public class NovaAttackDefinition : AttackDefinition
{
    [Min(0.1f)] public float radius = 2.5f;
    public GameObject castEffect;
    [Tooltip("A floor effect left under the caster and each target hit by the Nova.")]
    public GameObject groundEffect;

    public override IAttack Create()
    {
        return new NovaAttack(radius, castEffect, groundEffect);
    }
}
