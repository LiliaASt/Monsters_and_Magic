using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
internal sealed class RushSpriteVisual : MonoBehaviour
{
    private readonly List<SpriteRenderer> visibleLayers = new(2);
    private readonly List<Layer> layers = new(2);
    private SpriteRenderer body;
    private Material rushMaterial;
    private Vector2 direction;

    internal static RushSpriteVisual Create(Transform actor, Material material)
    {
        var root = new GameObject("Rush sprite visual");
        root.transform.SetParent(actor, false);
        var visual = root.AddComponent<RushSpriteVisual>();
        visual.enabled = false;
        visual.body = ActorVisual.FindSprite(actor);
        visual.rushMaterial = material;
        return visual;
    }

    internal void Show(Vector2 worldDirection)
    {
        direction = worldDirection.normalized;
        if (enabled || body == null)
            return;

        enabled = true;
        Refresh();
    }

    internal void Hide() => enabled = false;

    private void LateUpdate() => Refresh();

    private void OnDisable()
    {
        foreach (Layer layer in layers)
            layer.Hide(rushMaterial);
    }

    private void Refresh()
    {
        if (body == null)
        {
            Hide();
            return;
        }

        // A layered run pose can acquire an upper-body renderer during the rush.
        // Keep the samples beside the visual hierarchy so they never become source layers.
        body.GetComponentsInChildren(false, visibleLayers);
        Vector3 extent = body.bounds.extents;
        float length = .5f * (extent.x * Mathf.Abs(direction.x) + extent.y * Mathf.Abs(direction.y));
        Layer primary = FindLayer(body);
        foreach (SpriteRenderer renderer in visibleLayers)
        {
            if (!renderer.enabled || renderer.sprite == null || renderer.forceRenderingOff)
                continue;

            Layer layer = renderer == body ? primary : FindLayer(renderer);
            layer.Show(rushMaterial, primary.OriginalMaterial, direction * length, transform.lossyScale);
        }

        foreach (Layer layer in layers)
            if (layer.Source == null || !layer.Source.enabled || !layer.Source.gameObject.activeInHierarchy ||
                layer.Source.sprite == null || layer.Source.forceRenderingOff)
                layer.Hide(rushMaterial);
    }

    private Layer FindLayer(SpriteRenderer renderer)
    {
        foreach (Layer layer in layers)
            if (layer.Source == renderer)
                return layer;

        var added = new Layer(transform, renderer, rushMaterial);
        layers.Add(added);
        return added;
    }

    private sealed class Layer
    {
        internal SpriteRenderer Source { get; }
        internal Material OriginalMaterial { get; private set; }

        private readonly SpriteRenderer farEcho;
        private readonly SpriteRenderer nearEcho;

        internal Layer(Transform parent, SpriteRenderer source, Material material)
        {
            Source = source;
            farEcho = CreateEcho(parent, source.gameObject.layer, material);
            nearEcho = CreateEcho(parent, source.gameObject.layer, material);
        }

        internal void Show(Material effect, Material inherited, Vector2 trail, Vector3 parentScale)
        {
            if (Source.sharedMaterial != effect)
            {
                OriginalMaterial = Source.sharedMaterial;
                Source.sharedMaterial = effect;
            }
            else if (OriginalMaterial == null)
                OriginalMaterial = inherited;

            Vector3 scale = Source.transform.lossyScale;
            scale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
            // These closely spaced samples use the actual sprite mesh and UVs, including packed or flipped frames.
            DrawEcho(farEcho, trail, scale, .19f, 4);
            DrawEcho(nearEcho, trail * .48f, scale, .35f, 2);
        }

        internal void Hide(Material effect)
        {
            if (Source != null && Source.sharedMaterial == effect)
                Source.sharedMaterial = OriginalMaterial;

            if (farEcho != null)
                farEcho.enabled = false;
            if (nearEcho != null)
                nearEcho.enabled = false;
        }

        private void DrawEcho(SpriteRenderer echo, Vector2 offset, Vector3 scale, float alpha, int depth)
        {
            Transform sample = echo.transform;
            Transform sprite = Source.transform;
            sample.SetPositionAndRotation(sprite.position - (Vector3)offset, sprite.rotation);
            sample.localScale = scale;

            echo.sprite = Source.sprite;
            echo.flipX = Source.flipX;
            echo.flipY = Source.flipY;
            echo.sortingLayerID = Source.sortingLayerID;
            echo.sortingOrder = Source.sortingOrder - depth;
            echo.spriteSortPoint = Source.spriteSortPoint;
            echo.maskInteraction = Source.maskInteraction;
            Color color = Source.color;
            color.a *= alpha;
            echo.color = color;
            echo.enabled = true;
        }

        private static SpriteRenderer CreateEcho(Transform parent, int layer, Material material)
        {
            var sample = new GameObject("Rush sprite echo") { layer = layer };
            sample.transform.SetParent(parent, false);
            var echo = sample.AddComponent<SpriteRenderer>();
            echo.enabled = false;
            echo.sharedMaterial = material;
            return echo;
        }
    }
}
