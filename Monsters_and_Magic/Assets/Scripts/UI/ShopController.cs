using System;
using UnityEngine;

[RequireComponent(typeof(ShopView))]
public class ShopController : MonoBehaviour
{
    [SerializeField] private ShopConfig shopConfig;

    private ShopView view;
    private Offer[] offers;

    private void Awake()
    {
        view = GetComponent<ShopView>();
    }

    private void Start()
    {
        if (shopConfig == null)
        {
            Debug.LogError("ShopConfig не назначен в Inspector!");
            return;
        }

        offers = new[]
        {
            new Offer(view.DamageUpgrade, shopConfig.damageUpgradeCosts, shopConfig.maxDamageLevel,
                hero => hero.DamageLevel, hero => hero.UpgradeDamage()),
            new Offer(view.HealthUpgrade, shopConfig.healthUpgradeCosts, shopConfig.maxHealthLevel,
                hero => hero.HealthLevel, hero => hero.UpgradeHealth()),
            new Offer(view.SpeedUpgrade, shopConfig.attackSpeedUpgradeCosts, shopConfig.maxAttackSpeedLevel,
                hero => hero.AttackSpeedLevel, hero => hero.UpgradeAttackSpeed())
        };

        foreach (Offer offer in offers)
            offer.Row.Bind(() => Buy(offer));
        view.SetBackButtonClick(GoBack);

        Refresh();
    }

    private void Refresh()
    {
        var player = GameContext.Instance.Player;
        var hero = player.SelectedHero;
        int crystals = player.Resources.Get(CurrencyIds.Crystals);

        view.SetCrystals(crystals);

        foreach (Offer offer in offers)
        {
            int level = offer.GetLevel(hero);
            offer.Row.Show(level, offer.MaxLevel, offer.GetPrice(level), crystals);
        }
    }

    private void Buy(Offer offer)
    {
        var context = GameContext.Instance;
        var player = context.Player;
        var hero = player.SelectedHero;
        if (offer.GetPrice(offer.GetLevel(hero)) is not int price || !player.Resources.Spend(CurrencyIds.Crystals, price))
            return;

        offer.Upgrade(hero);
        context.Profile.MarkChanged();
        context.Save();
        Refresh();
    }

    private void GoBack()
    {
        GameContext.Instance.Flow.OpenMenu();
    }

    private readonly struct Offer
    {
        private readonly int[] prices;

        public readonly ShopView.UpgradeRow Row;
        public readonly int MaxLevel;
        public readonly Func<Hero, int> GetLevel;
        public readonly Action<Hero> Upgrade;

        public Offer(ShopView.UpgradeRow row, int[] prices, int maxLevel, Func<Hero, int> getLevel, Action<Hero> upgrade)
        {
            Row = row;
            this.prices = prices;
            MaxLevel = maxLevel;
            GetLevel = getLevel;
            Upgrade = upgrade;
        }

        public int? GetPrice(int level)
        {
            if (level < 0 || level >= MaxLevel || prices == null || level >= prices.Length || prices[level] < 0)
                return null;

            return prices[level];
        }
    }
}
