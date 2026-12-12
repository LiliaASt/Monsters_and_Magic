using System;
using UnityEngine;
using UnityEngine.U2D;

[CreateAssetMenu(fileName = "Hero_Default", menuName = "Monsters and Magic/Hero Config")]
public class HeroConfig : ScriptableObject
{
    [Header("Общее")]
    public string id = "hero_default";
    public string displayName = "Герой";
    public Sprite portrait;
    public bool availableFromStart = true;

    [Header("Характеристики")]
    public float maxHealth = 100f;
    public float regenPerSec = 0f;
    public float moveSpeed = 3f;
    [Min(0f)] public float armor;
    [Min(0f)] public float hitProtectionSeconds = .45f;

    [Header("Атаки со старта")]
    public AttackDefinition baseAttack;
    [Tooltip("Дополнительные стартовые атаки.")]
    public AttackDefinition[] startingAttacks = Array.Empty<AttackDefinition>();

    [Header("Все доступные заклинания (пул для LevelUp)")]
    public AttackDefinition[] availableAttacks = Array.Empty<AttackDefinition>();
    [Tooltip("Показывать все доступные усиления при повышении уровня.")]
    public bool chooseFromAllAttacks;
    public RunTalent[] classTalents = Array.Empty<RunTalent>();

    [Header("Визуал")]
    public SpriteAnimationProfile animationProfile;

    [HideInInspector] public SpriteAtlas spriteAtlas;
    [HideInInspector] public float idleFps = 4f;
    [HideInInspector] public float runFps = 10f;
    [HideInInspector] public float castFps = 6f;
    [HideInInspector] public float deathFps = 18f;

    [Tooltip("Exposure in stops for the hero sprite.")]
    [Range(-2f, 2f)] public float spriteExposure;
    [HideInInspector] public int spellReleaseFrame = -1;
    [HideInInspector] public Vector2 spellReleaseOffset;

    [Tooltip("Optional sprite material for this hero's lighting.")]
    public Material spriteMaterial;
    [HideInInspector] public Vector2[] runningCastWaists = Array.Empty<Vector2>();
    [HideInInspector] public Vector2 runningSpellReleaseOffset;
}
