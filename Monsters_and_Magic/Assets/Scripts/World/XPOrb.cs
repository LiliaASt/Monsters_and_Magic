using UnityEngine;

/// <summary>
/// Experience orb dropped by enemies. One entity, several tiers: the color
/// encodes the XP value.
/// </summary>
public class XPOrb : AttractedPickup
{
    [SerializeField] private SpriteRenderer sprite;

    internal int Value { get; private set; }

    public void Initialize(int xp)
    {
        Value = xp;

        GameCatalog.OrbSettings settings = GameCatalog.Load()?.orbs;
        Color color = new Color(0.55f, 2.4f, 3.2f, 1f);
        float scale = 0.42f;

        if (settings != null)
        {
            if (xp >= settings.largeXp)
            {
                color = settings.largeColor;
                scale = settings.largeScale;
            }
            else if (xp >= settings.mediumXp)
            {
                color = settings.mediumColor;
                scale = settings.mediumScale;
            }
            else
            {
                color = settings.smallColor;
                scale = settings.smallScale;
            }
        }

        if (sprite != null)
            sprite.color = color;

        if (Visual != null)
            Visual.localScale = Vector3.one * scale;
    }

    protected override bool TryCollect(HeroActor hero)
    {
        hero.GainXP(Value);
        return true;
    }
}
