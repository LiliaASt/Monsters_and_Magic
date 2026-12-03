using UnityEngine;

[CreateAssetMenu(fileName = "ShopConfig", menuName = "Monsters and Magic/Shop Config")]
public class ShopConfig : ScriptableObject
{
    [Header("Улучшение урона")]
    public int[] damageUpgradeCosts = { 50, 100, 200, 400, 800 };
    public float damageBonusPerLevel = 0.1f; // +10% урона за уровень
    public int maxDamageLevel = 5;

    [Header("Улучшение здоровья")]
    public int[] healthUpgradeCosts = { 50, 100, 200, 400, 800 };
    public float healthBonusPerLevel = 0.1f; // +10% HP за уровень
    public int maxHealthLevel = 5;

    [Header("Улучшение скорости атаки")]
    public int[] attackSpeedUpgradeCosts = { 50, 100, 200, 400, 800 };
    public float attackSpeedBonusPerLevel = 0.08f; // +8% скорости за уровень
    public int maxAttackSpeedLevel = 5;
}