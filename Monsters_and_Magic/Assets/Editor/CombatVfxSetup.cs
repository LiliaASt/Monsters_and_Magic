using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class CombatVfxSetup
{
    [MenuItem("Tools/Monsters and Magic/Validate Combat VFX")]
    public static void Build()
    {
        Validate();
    }

    public static void BuildFromCommandLine()
    {
        EditorApplication.Exit(Validate() ? 0 : 1);
    }

    private static bool Validate()
    {
        string[] roots = { "Assets/Prefabs/VFX", "Assets/Prefabs/Combat" };
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", roots);
        if (prefabGuids.Length == 0)
        {
            Debug.LogError("No combat or VFX prefabs were found.");
            return false;
        }

        var shaders = new HashSet<Shader>();
        bool valid = true;
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"Could not load {path}.");
                valid = false;
                continue;
            }

            if (prefab.GetComponent<Projectile>() != null &&
                (prefab.GetComponent<Rigidbody2D>() == null || prefab.GetComponent<Collider2D>() is not { isTrigger: true }))
            {
                Debug.LogError($"{path}: the projectile needs a Rigidbody2D and a trigger collider.", prefab);
                valid = false;
            }

            foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0)
                    continue;

                Debug.LogError($"{path}: missing component script on {child.name}.", prefab);
                valid = false;
            }

            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                        continue;

                    Shader shader = material.shader;
                    if (shader == null || shader.name == "Hidden/InternalErrorShader" ||
                        shaders.Add(shader) && ShaderUtil.ShaderHasError(shader))
                    {
                        Debug.LogError($"{path}: {material.name} has an invalid shader.", material);
                        valid = false;
                    }
                }
            }
        }

        if (valid)
            Debug.Log($"Validated {prefabGuids.Length} combat and VFX prefabs.");
        return valid;
    }
}
