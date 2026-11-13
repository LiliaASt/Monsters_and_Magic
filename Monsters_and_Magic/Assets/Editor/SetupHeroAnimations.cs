using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Imports the two 3x3 hero atlases, creates clips and one shared Animator
/// state machine, then wires the animated hero into the Game scene.
/// </summary>
public static class SetupHeroAnimations
{
    private const string SourceRoot = "/tmp/game_chars";
    private const string TargetFolder = "Assets/Characters";
    private const string ControllerPath = TargetFolder + "/HeroAnimator.controller";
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
            CreateClips(atlasPath, character);
        }

        AnimatorController controller = CreateAnimatorController();
        AnimatorOverrideController elf = CreateOverride(
            controller, "Hero_ElfAnimator", "elf");
        AnimatorOverrideController wingedMage = CreateOverride(
            controller, "Hero_WingedMageAnimator", "winged_mage");
        CreateHeroConfigs(elf, wingedMage);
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

    private static void CreateClips(string atlasPath, string character)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(atlasPath)
            .OfType<Sprite>()
            .ToArray();

        CreateClip(
            TargetFolder + "/" + character + "_Idle.anim",
            sprites.Where(sprite => sprite.name.StartsWith("idle")).ToArray(),
            4f,
            true);
        CreateClip(
            TargetFolder + "/" + character + "_Run.anim",
            sprites.Where(sprite => sprite.name.StartsWith("run")).ToArray(),
            10f,
            true);
        CreateClip(
            TargetFolder + "/" + character + "_Cast.anim",
            sprites.Where(sprite => sprite.name.StartsWith("cast")).ToArray(),
            6f,
            false);
    }

    private static void CreateClip(
        string path,
        Sprite[] frames,
        float fps,
        bool loop)
    {
        if (frames == null || frames.Length == 0)
            throw new InvalidOperationException("No frames for " + path);

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        var keys = new ObjectReferenceKeyframe[frames.Length + (loop ? 1 : 0)];

        for (int i = 0; i < frames.Length; i++)
        {
            keys[i].time = i / fps;
            keys[i].value = frames[i];
        }

        if (loop)
        {
            keys[frames.Length].time = frames.Length / fps;
            keys[frames.Length].value = frames[0];
        }

        AnimationUtility.SetObjectReferenceCurve(
            clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
            keys);

        if (!loop)
            clip.wrapMode = WrapMode.Once;

        EditorUtility.SetDirty(clip);
    }

    private static AnimatorController CreateAnimatorController()
    {
        AnimatorController animator = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            ControllerPath);

        if (animator == null)
            animator = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        EnsureParameter(animator, "IsMoving", AnimatorControllerParameterType.Bool);
        EnsureParameter(animator, "Cast", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = animator.layers[0].stateMachine;
        AnimatorState idle = GetOrCreateState(machine, "Idle");
        AnimatorState walk = GetOrCreateState(machine, "Walk");
        AnimatorState cast = GetOrCreateState(machine, "Cast");

        idle.motion = LoadClip("elf_Idle");
        walk.motion = LoadClip("elf_Run");
        cast.motion = LoadClip("elf_Cast");
        machine.defaultState = idle;

        SetTransition(idle, walk, AnimatorConditionMode.If, "IsMoving");
        SetTransition(walk, idle, AnimatorConditionMode.IfNot, "IsMoving");

        AnimatorStateTransition anyToCast = machine.anyStateTransitions.FirstOrDefault(
            transition => transition.destinationState == cast);

        if (anyToCast == null)
            anyToCast = machine.AddAnyStateTransition(cast);

        foreach (AnimatorCondition condition in anyToCast.conditions.ToArray())
            anyToCast.RemoveCondition(condition);

        anyToCast.AddCondition(AnimatorConditionMode.If, 0f, "Cast");
        anyToCast.duration = 0f;
        anyToCast.canTransitionToSelf = false;

        AnimatorStateTransition castToIdle = cast.transitions.FirstOrDefault(
            transition => transition.destinationState == idle);

        if (castToIdle == null)
            castToIdle = cast.AddTransition(idle);

        castToIdle.duration = 0.05f;
        castToIdle.hasExitTime = true;
        castToIdle.exitTime = 0.95f;

        EditorUtility.SetDirty(animator);
        return animator;
    }

    private static AnimatorState GetOrCreateState(
        AnimatorStateMachine machine,
        string name)
    {
        AnimatorState state = machine.states
            .Select(child => child.state)
            .FirstOrDefault(candidate => candidate.name == name);
        return state ?? machine.AddState(name);
    }

    private static void SetTransition(
        AnimatorState from,
        AnimatorState to,
        AnimatorConditionMode mode,
        string parameter)
    {
        AnimatorStateTransition transition = from.transitions.FirstOrDefault(
            candidate => candidate.destinationState == to);

        if (transition == null)
            transition = from.AddTransition(to);

        transition.duration = 0f;
        transition.hasExitTime = false;
        foreach (AnimatorCondition condition in transition.conditions.ToArray())
            transition.RemoveCondition(condition);

        transition.AddCondition(mode, 0f, parameter);
    }

    private static void EnsureParameter(
        AnimatorController animator,
        string name,
        AnimatorControllerParameterType type)
    {
        if (animator.parameters.All(parameter => parameter.name != name))
            animator.AddParameter(name, type);
    }

    private static AnimationClip LoadClip(string name)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            TargetFolder + "/" + name + ".anim");

        if (clip == null)
            throw new InvalidOperationException("Missing animation clip: " + name);

        return clip;
    }

    private static AnimatorOverrideController CreateOverride(
        AnimatorController baseController,
        string assetName,
        string character)
    {
        string path = TargetFolder + "/" + assetName + ".overrideController";
        AnimatorOverrideController overrideController =
            AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);

        if (overrideController == null)
        {
            overrideController = new AnimatorOverrideController(baseController);
            AssetDatabase.CreateAsset(overrideController, path);
        }

        overrideController.runtimeAnimatorController = baseController;
        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        overrideController.GetOverrides(overrides);

        for (int i = 0; i < overrides.Count; i++)
        {
            AnimationClip original = overrides[i].Key;
            AnimationClip replacement = original;

            if (original.name == "elf_Idle")
                replacement = LoadClip(character + "_Idle");
            else if (original.name == "elf_Run")
                replacement = LoadClip(character + "_Run");
            else if (original.name == "elf_Cast")
                replacement = LoadClip(character + "_Cast");

            overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(
                original,
                replacement);
        }

        overrideController.ApplyOverrides(overrides);
        EditorUtility.SetDirty(overrideController);
        return overrideController;
    }

    private static void CreateHeroConfigs(
        RuntimeAnimatorController elf,
        RuntimeAnimatorController wingedMage)
    {
        HeroConfig defaultHero = AssetDatabase.LoadAssetAtPath<HeroConfig>(
            "Assets/Configs/Hero_Default.asset");

        if (defaultHero == null)
            throw new InvalidOperationException("Hero_Default.asset is missing.");

        defaultHero.displayName = "Эльф";
        defaultHero.animator = elf;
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
        winged.animator = wingedMage;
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

        if (animator == null)
            animator = visual.gameObject.AddComponent<Animator>();

        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<
            RuntimeAnimatorController>(
                TargetFolder + "/Hero_ElfAnimator.overrideController");
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        HeroAnimationPresenter presenter = hero.GetComponent<HeroAnimationPresenter>();

        if (presenter == null)
            presenter = hero.gameObject.AddComponent<HeroAnimationPresenter>();

        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("animator").objectReferenceValue = animator;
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
