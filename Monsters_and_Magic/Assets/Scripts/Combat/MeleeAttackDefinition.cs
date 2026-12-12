using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAttack", menuName = "Monsters and Magic/Attacks/Melee")]
public class MeleeAttackDefinition : AttackDefinition
{
    public GameObject hitEffect;
    [Min(0f)] public float cleaveRadius;
    [Min(0)] public int cleaveTargets;
    [Range(0f, 1f)] public float cleaveStrength = .6f;

    public override IAttack Create()
    {
        return new MeleeAttack(this);
    }
}
