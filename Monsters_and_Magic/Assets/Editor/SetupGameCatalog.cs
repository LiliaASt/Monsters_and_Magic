using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SetupGameCatalog
{
    private const string CatalogPath = "Assets/Resources/GameCatalog.asset";

    [MenuItem("Tools/Monsters and Magic/Setup Game Catalog")]
    public static void Setup()
    {
        EnsureFolder("Assets/Resources");
        GameCatalog catalog = GameCatalog.Load();
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<GameCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        if (catalog.enemyTemplate == null)
            catalog.enemyTemplate = AssetDatabase.LoadAssetAtPath<EnemyActor>("Assets/Prefabs/Entities/Grunt.prefab");
        if (catalog.presentation.shadowSprite == null)
            catalog.presentation.shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/ShadowBlob.png");
        if (catalog.presentation.xpOrbPrefab == null)
            catalog.presentation.xpOrbPrefab = AssetDatabase.LoadAssetAtPath<XPOrb>("Assets/Prefabs/World/XPOrb.prefab");

        var locations = catalog.locations.Where(location => location != null).Distinct().ToList();
        var defaultMap = AssetDatabase.LoadAssetAtPath<MapConfig>("Assets/Configs/World/DefaultMapConfig.asset");
        foreach (string guid in AssetDatabase.FindAssets("t:StageConfig", new[] { "Assets/Configs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var stage = AssetDatabase.LoadAssetAtPath<StageConfig>(path);
            if (stage == null)
                continue;

            if (stage.location == null && stage.waveRules != null)
            {
                string locationPath = Path.ChangeExtension(path, null) + "Location.asset";
                LocationConfig location = AssetDatabase.LoadAssetAtPath<LocationConfig>(locationPath);
                if (location == null)
                {
                    location = ScriptableObject.CreateInstance<LocationConfig>();
                    location.locationName = stage.name;
                    location.map = defaultMap;
                    location.waves = stage.waveRules;
                    AssetDatabase.CreateAsset(location, locationPath);
                }

                stage.location = location;
                EditorUtility.SetDirty(stage);
            }

            if (stage.location != null && !locations.Contains(stage.location))
                locations.Add(stage.location);
        }

        catalog.locations = locations.ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log($"Game catalog ready: {catalog.heroes.Length} heroes, {catalog.locations.Length} locations.", catalog);
    }

    [MenuItem("Assets/Create/Monsters and Magic/New Enemy")]
    public static void CreateEnemy()
    {
        EnemyActor template = GameCatalog.Load()?.enemyTemplate;
        if (template == null || template.transform.parent != null || !PrefabUtility.IsPartOfPrefabAsset(template.gameObject))
        {
            Debug.LogError("Assign the root EnemyActor of a working prefab to GameCatalog.enemyTemplate.");
            return;
        }

        var templateData = new SerializedObject(template);
        if (templateData.FindProperty("enemies").objectReferenceValue == null ||
            templateData.FindProperty("healthBar").objectReferenceValue == null)
        {
            Debug.LogError("The enemy template needs the shared enemy set and a health bar.", template);
            return;
        }

        string selectedPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        string folder = string.IsNullOrEmpty(selectedPath) ? "Assets/Configs" :
            AssetDatabase.IsValidFolder(selectedPath) ? selectedPath : Path.GetDirectoryName(selectedPath);
        folder = folder.Replace('\\', '/');
        string configPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/NewEnemy.asset");
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/NewEnemy.prefab");

        GameObject instance = null;
        EnemyConfig config = null;
        try
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(template.gameObject);
            instance.name = Path.GetFileNameWithoutExtension(prefabPath);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath, out bool prefabSaved);
            if (!prefabSaved || prefab == null || PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.Variant)
                throw new InvalidOperationException($"Could not create an enemy variant at {prefabPath}.");

            config = ScriptableObject.CreateInstance<EnemyConfig>();
            config.prefab = prefab.GetComponent<EnemyActor>();
            AssetDatabase.CreateAsset(config, configPath);
            if (!AssetDatabase.Contains(config))
                throw new InvalidOperationException($"Could not create the enemy config at {configPath}.");

            Selection.activeObject = config;
            Debug.Log($"Created an enemy config and prefab variant in {folder}.", config);
        }
        catch
        {
            AssetDatabase.DeleteAsset(configPath);
            AssetDatabase.DeleteAsset(prefabPath);
            if (config != null && !AssetDatabase.Contains(config))
                Object.DestroyImmediate(config);
            throw;
        }
        finally
        {
            if (instance != null)
                Object.DestroyImmediate(instance);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
