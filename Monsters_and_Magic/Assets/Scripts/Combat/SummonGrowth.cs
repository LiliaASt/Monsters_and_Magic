internal sealed class SummonGrowth
{
    private readonly RunTalentState talents;
    private readonly AttackDefinition source;
    private int cachedRevision = -1;
    private (float Health, float Damage, float AttackSpeed) multipliers;

    internal SummonGrowth(RunTalentState talents, AttackDefinition source)
    {
        this.talents = talents;
        this.source = source;
    }

    internal int Revision => talents.Revision;

    internal (float Health, float Damage, float AttackSpeed) GetMultipliers()
    {
        if (cachedRevision != Revision)
        {
            multipliers = (
                1f + talents.Get(TalentEffect.BroodHatchlingHealth, source),
                1f + talents.Get(TalentEffect.BroodHatchlingDamage, source),
                1f + talents.Get(TalentEffect.BroodHatchlingAttackSpeed, source));
            cachedRevision = Revision;
        }

        return multipliers;
    }
}
