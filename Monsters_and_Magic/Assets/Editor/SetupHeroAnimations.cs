using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

public static class SetupHeroAnimations
{
    [MenuItem("Tools/Monsters and Magic/Validate Hero Animations")]
    public static void Setup()
    {
        Validate();
    }

    public static void SetupFromCommandLine()
    {
        EditorApplication.Exit(Validate() ? 0 : 1);
    }

    private static bool Validate()
    {
        GameCatalog catalog = GameCatalog.Load();
        if (catalog == null || catalog.heroes.Length == 0)
        {
            Debug.LogError("Add heroes to the GameCatalog before validating their animations.");
            return false;
        }

        var ids = new HashSet<string>();
        bool valid = true;
        foreach (HeroConfig hero in catalog.heroes)
        {
            if (hero == null || string.IsNullOrWhiteSpace(hero.id) || !ids.Add(hero.id))
            {
                Debug.LogError("The hero catalog contains an empty entry or a missing or duplicate ID.", catalog);
                valid = false;
                continue;
            }

            SpriteAnimationProfile profile = hero.animationProfile;
            SpriteAtlas atlas = profile != null ? profile.atlas : hero.spriteAtlas;
            valid &= CheckFrames(hero, profile?.idle, atlas, "idle", required: true);
            valid &= CheckFrames(hero, profile?.move, atlas, "run", required: true);
            valid &= CheckFrames(hero, profile?.release, atlas, "cast", required: false);
        }

        if (valid)
            Debug.Log($"Validated animations for {catalog.heroes.Length} catalog heroes.", catalog);
        return valid;
    }

    private static bool CheckFrames(HeroConfig hero, Sprite[] frames, SpriteAtlas atlas, string clip, bool required)
    {
        bool explicitFrames = frames is { Length: > 0 };
        bool valid = explicitFrames ? frames.All(frame => frame != null) : HasFirstFrame(atlas, clip);
        if (!valid)
        {
            string message = $"{hero.name}: the '{clip}' animation is incomplete or missing.";
            if (required || explicitFrames)
                Debug.LogError(message, hero);
            else
                Debug.LogWarning(message, hero);
        }

        return valid || !required && !explicitFrames;
    }

    private static bool HasFirstFrame(SpriteAtlas atlas, string clip)
    {
        Sprite frame = atlas != null ? atlas.GetSprite(clip + "_0") : null;
        if (frame == null)
            return false;

        if (!EditorUtility.IsPersistent(frame))
            Object.DestroyImmediate(frame);
        return true;
    }
}
