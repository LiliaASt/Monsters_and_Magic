using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

/// <summary>
/// Imports hero sprite atlases and exposes them as Unity SpriteAtlas assets
/// that HeroConfig references directly.
/// </summary>
public static class SetupHeroAnimations
{
    private const string SourceRoot = "/tmp/game_chars";
    private const string TargetFolder = "Assets/Characters";
    private const float PivotX = 0.5f;
    private const float PivotY = 0.046875f;

    [MenuItem("Tools/Monsters and Magic/Setup Hero Animations")]
    public static void Setup()
    {
        EnsureFolder(TargetFolder);

        foreach (string character in new[] { "elf", "winged_mage" })
        {
            string atlasPath = TargetFolder + "/" + character + "_atlas.png";
            CopyAtlasIfNeeded(character, atlasPath);
            ImportAtlas(atlasPath);
        }

        SpriteAtlas elfAtlas = CreateSpriteAtlas("elf", "Elf");
        SpriteAtlas wingedMageAtlas = CreateSpriteAtlas(
            "winged_mage", "WingedMage");
        CreateHeroConfigs(elfAtlas, wingedMageAtlas);
        SetupGameCatalog.Setup();
        ApplyGameContext();
        ApplyGameScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HeroAnim] setup complete.");
    }

    public static void SetupFromCommandLine()
    {
        Setup();
    }

    private static void CopyAtlasIfNeeded(string character, string atlasPath)
    {
        if (File.Exists(Path.GetFullPath(atlasPath)))
            return;

        string source = SourceRoot + "/" + character + "/" + character + "_atlas_3x3.png";

        if (!File.Exists(source))
            throw new FileNotFoundException("Hero atlas source not found: " + source);

        File.Copy(source, atlasPath);
    }

    private static void ImportAtlas(string path)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 256f;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider =
            factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();
        dataProvider.SetSpriteRects(
            PreserveSpriteIds(dataProvider.GetSpriteRects(), CreateSpriteRects()));
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static SpriteRect[] PreserveSpriteIds(
        SpriteRect[] current,
        SpriteRect[] next)
    {
        foreach (SpriteRect rect in next)
        {
            SpriteRect previous = current.FirstOrDefault(
                candidate => candidate.name == rect.name);
            rect.spriteID = previous != null ? previous.spriteID : GUID.Generate();
        }

        return next;
    }

    private static SpriteRect[] CreateSpriteRects()
    {
        var rects = new List<SpriteRect>();

        for (int row = 0; row < 3; row++)
        {
            string action = row switch
            {
                0 => "idle",
                1 => "run",
                _ => "cast"
            };

            for (int column = 0; column < 3; column++)
            {
                rects.Add(new SpriteRect
                {
                    name = action + "_" + column,
                    rect = new Rect(column * 512f, (2 - row) * 384f, 512f, 384f),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(PivotX, PivotY)
                });
            }
        }

        return rects.ToArray();
    }

    private static SpriteAtlas CreateSpriteAtlas(string character, string assetName)
    {
        string path = TargetFolder + "/" + assetName + ".spriteatlas";
        SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);

        if (atlas != null)
            return atlas;

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(
                TargetFolder + "/" + character + "_atlas.png")
            .OfType<Sprite>()
            .ToArray();

        if (sprites.Length == 0)
            throw new InvalidOperationException(
                "No sprites found for atlas: " + character);

        atlas = new SpriteAtlas();
        AssetDatabase.CreateAsset(atlas, path);
        atlas.Add(sprites);
        EditorUtility.SetDirty(atlas);
        return atlas;
    }

    private static void CreateHeroConfigs(
        SpriteAtlas elf,
        SpriteAtlas wingedMage)
    {
        HeroConfig defaultHero = AssetDatabase.LoadAssetAtPath<HeroConfig>(
            "Assets/Configs/Hero_Default.asset");

        if (defaultHero == null)
            throw new InvalidOperationException("Hero_Default.asset is missing.");

        defaultHero.displayName = "Эльф";
        defaultHero.spriteAtlas = elf;
        defaultHero.idleFps = 4f;
        defaultHero.runFps = 10f;
        defaultHero.castFps = 6f;
        EditorUtility.SetDirty(defaultHero);

        string wingedPath = "Assets/Configs/Hero_WingedMage.asset";
        HeroConfig winged = AssetDatabase.LoadAssetAtPath<HeroConfig>(wingedPath);

        if (winged == null)
        {
            winged = ScriptableObject.CreateInstance<HeroConfig>();
            AssetDatabase.CreateAsset(winged, wingedPath);
        }

        winged.id = "hero_winged_mage";
        winged.displayName = "Крылатый маг";
        winged.maxHealth = defaultHero.maxHealth;
        winged.regenPerSec = defaultHero.regenPerSec;
        winged.moveSpeed = defaultHero.moveSpeed;
        winged.startingAttacks = defaultHero.startingAttacks.ToArray();
        winged.spriteAtlas = wingedMage;
        winged.idleFps = 4f;
        winged.runFps = 10f;
        winged.castFps = 6f;
        EditorUtility.SetDirty(winged);
    }

    private static void ApplyGameContext()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/Scenes/MainMenu.unity",
            OpenSceneMode.Single);
        GameContext context = UnityEngine.Object.FindFirstObjectByType<GameContext>();

        if (context == null)
            throw new InvalidOperationException("GameContext is missing in MainMenu.");

        HeroConfig elf = AssetDatabase.LoadAssetAtPath<HeroConfig>(
            "Assets/Configs/Hero_Default.asset");
        HeroConfig winged = AssetDatabase.LoadAssetAtPath<HeroConfig>(
            "Assets/Configs/Hero_WingedMage.asset");

        SerializedObject serialized = new SerializedObject(context);
        SetAssetArray(serialized.FindProperty("heroConfigs"), elf, winged);
        SetAssetArray(serialized.FindProperty("startingHeroes"), elf, winged);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetAssetArray(
        SerializedProperty property,
        params UnityEngine.Object[] assets)
    {
        property.arraySize = assets.Length;

        for (int i = 0; i < assets.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
    }

    private static void ApplyGameScene()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/Scenes/Game.unity",
            OpenSceneMode.Single);
        HeroActor hero = UnityEngine.Object.FindFirstObjectByType<HeroActor>();

        if (hero == null)
            throw new InvalidOperationException("HeroActor is missing in Game.");

        Transform visual = hero.transform.Find("Visual");

        if (visual == null)
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(hero.transform, false);
        }

        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();

        if (renderer == null)
            renderer = visual.gameObject.AddComponent<SpriteRenderer>();

        renderer.sprite = LoadSprite("Assets/Characters/elf_atlas.png", "idle_0");
        renderer.color = Color.white;

        Animator animator = visual.GetComponent<Animator>();

        if (animator != null)
            UnityEngine.Object.DestroyImmediate(animator, true);

        HeroAnimationPresenter presenter = hero.GetComponent<HeroAnimationPresenter>();

        if (presenter == null)
            presenter = hero.gameObject.AddComponent<HeroAnimationPresenter>();

        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("sprite").objectReferenceValue = renderer;
        serialized.FindProperty("actor").objectReferenceValue = hero;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        UpdateShadow(hero.transform, renderer);
        EditorSceneManager.SaveScene(scene);
    }

    private static Sprite LoadSprite(string atlasPath, string spriteName)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(atlasPath)
            .OfType<Sprite>()
            .FirstOrDefault(candidate => candidate.name == spriteName);

        if (sprite == null)
            throw new InvalidOperationException("Missing sprite: " + spriteName);

        return sprite;
    }

    private static void UpdateShadow(Transform hero, SpriteRenderer renderer)
    {
        Transform shadow = hero.Find("ShadowBlob");

        if (shadow == null || renderer.sprite == null)
            return;

        GameCatalog catalog = GameCatalog.Load();
        float width = renderer.sprite.bounds.size.x;
        float bottom = renderer.sprite.bounds.center.y
            - renderer.sprite.bounds.extents.y;
        float scale = Mathf.Clamp(
            width * (catalog != null ? catalog.presentation.shadowScale : 0.32f),
            0.3f,
            1.15f);

        shadow.localScale = new Vector3(scale, scale, 1f);
        shadow.localPosition = new Vector3(0f, bottom + 0.05f, 0f);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
