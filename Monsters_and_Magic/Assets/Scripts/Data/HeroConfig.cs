using System;
using UnityEngine;
using UnityEngine.U2D;

[CreateAssetMenu(fileName = "Hero_Default", menuName = "Monsters and Magic/Hero Config")]
public class HeroConfig : ScriptableObject
{
    [Header("Общее")]
    public string id = "hero_default";
    public string displayName = "Герой";

    [Header("Характеристики")]
    public float maxHealth = 100f;
    public float regenPerSec = 0f;
    public float moveSpeed = 3f;

    [Header("Стартовые заклинания")]
    public AttackDefinition[] startingAttacks = Array.Empty<AttackDefinition>();

    [Header("Все доступные заклинания (пул для LevelUp)")]
    public AttackDefinition[] availableAttacks = Array.Empty<AttackDefinition>();

    [Header("Визуал")]
    [Tooltip("Sprite atlas containing idle_N, run_N and cast_N frames.")]
    public SpriteAtlas spriteAtlas;

    [Min(0.1f)] public float idleFps = 4f;
    [Min(0.1f)] public float runFps = 10f;
    [Min(0.1f)] public float castFps = 6f;
}
