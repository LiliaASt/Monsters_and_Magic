using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(ShopView))]
public class ShopController : MonoBehaviour
{
    [SerializeField] private ShopConfig shopConfig;

    private ShopView view;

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

        view.SetDamageButtonClick(BuyDamage);
        view.SetHealthButtonClick(BuyHealth);
        view.SetSpeedButtonClick(BuySpeed);
        view.SetBackButtonClick(GoBack);

        Refresh();
    }

    private void Refresh()
    {
        var player = GameContext.Instance.Player;
        var hero = player.SelectedHero;
        int crystals = player.Resources.Get("crystals");

        view.SetCrystals(crystals);

        int dmgCost = GetCost(shopConfig.damageUpgradeCosts, hero.DamageLevel);
        view.SetDamageUpgrade(hero.DamageLevel, shopConfig.maxDamageLevel, dmgCost, crystals >= dmgCost);

        int hpCost = GetCost(shopConfig.healthUpgradeCosts, hero.HealthLevel);
        view.SetHealthUpgrade(hero.HealthLevel, shopConfig.maxHealthLevel, hpCost, crystals >= hpCost);

        int spdCost = GetCost(shopConfig.attackSpeedUpgradeCosts, hero.AttackSpeedLevel);
        view.SetSpeedUpgrade(hero.AttackSpeedLevel, shopConfig.maxAttackSpeedLevel, spdCost, crystals >= spdCost);
    }

    private int GetCost(int[] costs, int level)
    {
        if (level >= costs.Length) return int.MaxValue;
        return costs[level];
    }

    private void BuyDamage()
    {
        var player = GameContext.Instance.Player;
        var hero = player.SelectedHero;
        if (hero.DamageLevel >= shopConfig.maxDamageLevel) return;

        int cost = GetCost(shopConfig.damageUpgradeCosts, hero.DamageLevel);
        if (player.Resources.Get("crystals") < cost) return;

        player.Resources.Spend("crystals", cost);
        hero.UpgradeDamage();
        GameContext.Instance.Save();
        Refresh();
    }

    private void BuyHealth()
    {
        var player = GameContext.Instance.Player;
        var hero = player.SelectedHero;
        if (hero.HealthLevel >= shopConfig.maxHealthLevel) return;

        int cost = GetCost(shopConfig.healthUpgradeCosts, hero.HealthLevel);
        if (player.Resources.Get("crystals") < cost) return;

        player.Resources.Spend("crystals", cost);
        hero.UpgradeHealth();
        GameContext.Instance.Save();
        Refresh();
    }

    private void BuySpeed()
    {
        var player = GameContext.Instance.Player;
        var hero = player.SelectedHero;
        if (hero.AttackSpeedLevel >= shopConfig.maxAttackSpeedLevel) return;

        int cost = GetCost(shopConfig.attackSpeedUpgradeCosts, hero.AttackSpeedLevel);
        if (player.Resources.Get("crystals") < cost) return;

        player.Resources.Spend("crystals", cost);
        hero.UpgradeAttackSpeed();
        GameContext.Instance.Save();
        Refresh();
    }

    private void GoBack()
    {
        SceneManager.LoadScene("MainMenu");
    }
}