using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

public class Hero
{
    private readonly HeroConfig config;
    private readonly HeroState state;

    public string Id => state.id;
    public string DisplayName => config.displayName;
    public int GlobalLevel => state.globalLevel;
    public int CompletedLevels => state.completedLevels;
    public int CurrentLevel => state.currentLevel;

    public float BaseMaxHealth => config.maxHealth;
    public float RegenPerSec => config.regenPerSec;
    public float MoveSpeed => config.moveSpeed;

    public float MaxHealth => BaseMaxHealth * (1f + state.healthLevel * 0.1f);
    public float DamageMultiplier => 1f + state.damageLevel * 0.1f;
    public float AttackSpeedMultiplier => 1f + state.attackSpeedLevel * 0.08f;

    public IReadOnlyList<AttackDefinition> StartingAttacks => config.startingAttacks;
    public HeroConfig Config => config;

    public int DamageLevel => state.damageLevel;
    public int HealthLevel => state.healthLevel;
    public int AttackSpeedLevel => state.attackSpeedLevel;

    public SpriteAtlas SpriteAtlas => config.spriteAtlas;
    public float IdleFps => config.idleFps;
    public float RunFps => config.runFps;
    public float CastFps => config.castFps;

    public Hero(HeroConfig config, HeroState state)
    {
        this.config = config;
        this.state = state;
    }

    public void UpgradeDamage() => state.damageLevel++;
    public void UpgradeHealth() => state.healthLevel++;
    public void UpgradeAttackSpeed() => state.attackSpeedLevel++;

    public void SetGlobalLevel(int level) => state.globalLevel = level;

    public void SetProgress(int completedLevels, int currentLevel)
    {
        state.completedLevels = completedLevels;
        state.currentLevel = currentLevel;
    }

    public void CompleteLevel()
    {
        state.completedLevels++;
        state.currentLevel = state.completedLevels + 1;
        state.wins++;
    }

    public void RegisterDeath() => state.deaths++;
    public void AddKills(int amount) => state.totalKills += amount;
}