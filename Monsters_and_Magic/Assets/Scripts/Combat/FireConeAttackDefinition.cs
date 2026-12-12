using UnityEngine;

[CreateAssetMenu(fileName = "FireConeAttack", menuName = "Monsters and Magic/Attacks/Fire Cone")]
public sealed class FireConeAttackDefinition : AttackDefinition
{
    [Range(5f, 160f)] public float arcDegrees = 66f;
    [Min(.1f)] public float aimSeconds = .75f;
    public LayerMask targetLayers = ~0;
    public Material flameMaterial;
    public Material flameBodyMaterial;
    public ParticleSystem embersPrefab;

    public override IAttack Create()
    {
        return new FireConeAttack(this);
    }
}
