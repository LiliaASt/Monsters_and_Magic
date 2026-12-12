public sealed class CrystalPickup : AttractedPickup
{
    private Run run;
    private int amount;

    public void Initialize(Run run, int amount)
    {
        this.run = run;
        this.amount = amount;
    }

    protected override bool TryCollect(HeroActor hero)
    {
        if (run == null || run.State != RunState.Active || amount <= 0)
            return false;

        run.CollectCrystals(amount);
        return true;
    }
}
