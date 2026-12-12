using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the shared safe-area scale to the game's screen-space canvases.
/// </summary>
public static class SetupUiScaling
{
    [MenuItem("Tools/Monsters and Magic/Setup UI Scaling")]
    public static void Setup()
    {
        foreach (string prefab in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/UI_Package", "Assets/Prefabs/UI" })
                     .Select(AssetDatabase.GUIDToAssetPath))
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefab);
            int changed = contents.GetComponentsInChildren<Canvas>(true).Sum(Normalize);
            if (changed > 0)
                PrefabUtility.SaveAsPrefabAsset(contents, prefab);

            PrefabUtility.UnloadPrefabContents(contents);
        }

        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var scene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
            {
                var current = EditorSceneManager.GetActiveScene();
                if (current.path != scene.path)
                    current = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);

                int changed = current.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Canvas>(true)).Sum(Normalize);
                if (changed > 0)
                    EditorSceneManager.SaveScene(current);
            }
        }
        finally
        {
            if (previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[UISetup] all canvases normalized.");
    }

    private static int Normalize(Canvas canvas)
    {
        if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
            return 0;

        int changed = 0;
        var scaler = canvas.GetComponent<ResponsiveCanvasScaler>();
        if (scaler == null)
        {
            var original = canvas.GetComponent<CanvasScaler>();
            float pixelsPerUnit = original != null ? original.referencePixelsPerUnit : 100f;
            if (original != null)
                Object.DestroyImmediate(original);

            scaler = canvas.gameObject.AddComponent<ResponsiveCanvasScaler>();
            scaler.referencePixelsPerUnit = pixelsPerUnit;
            changed++;
        }

        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
            scaler.referenceResolution != ResponsiveCanvasScaler.ReferenceSize ||
            scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.Expand ||
            scaler.matchWidthOrHeight != .5f)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ResponsiveCanvasScaler.ReferenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = .5f;
            EditorUtility.SetDirty(scaler);
            PrefabUtility.RecordPrefabInstancePropertyModifications(scaler);
            changed++;
        }

        return changed;
    }
}
