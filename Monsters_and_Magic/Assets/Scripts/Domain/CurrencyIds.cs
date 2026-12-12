public static class CurrencyIds
{
    public const string Crystals = "crystals";
    public const string Aether = "aether";

    internal static string Canonicalize(string id)
    {
        return id == "1" ? Crystals : id;
    }
}

public enum ResourceKind
{
    Resource,
    StandardCurrency,
    PremiumCurrency
}
