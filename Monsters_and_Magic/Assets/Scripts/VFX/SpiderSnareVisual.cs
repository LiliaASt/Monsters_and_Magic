using UnityEngine;

[DisallowMultipleComponent]
public sealed class SpiderSnareVisual : MonoBehaviour
{
    private static readonly int Age = Shader.PropertyToID("_Age");
    private static readonly int FootBinding = Shader.PropertyToID("_FootBinding");

    [SerializeField] private Material silk;

    private MaterialPropertyBlock properties;
    private MeshRenderer groundThreads;
    private MeshRenderer footThreads;
    private float elapsed;

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        groundThreads = CreatePlane("Silk on the ground", new Vector2(2.35f, 2.05f), "Default", -30500);
        groundThreads.transform.localPosition = Vector3.back * .025f;

        footThreads = CreatePlane("Silk around the feet", new Vector2(1.17f, .49f), "VFX", 17);
        Camera camera = Camera.main;
        Quaternion view = camera != null ? camera.transform.rotation : transform.rotation;
        Transform feet = footThreads.transform;
        feet.position = transform.position + view * new Vector3(0f, .155f, -.10f);
        feet.rotation = view * Quaternion.Euler(0f, 0f, -7f);
    }

    private void OnEnable()
    {
        elapsed = 0f;
        Present();
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        Present();
    }

    private void Present()
    {
        properties.SetFloat(Age, elapsed);
        properties.SetFloat(FootBinding, 0f);
        groundThreads.SetPropertyBlock(properties);
        properties.SetFloat(FootBinding, 1f);
        footThreads.SetPropertyBlock(properties);
    }

    private MeshRenderer CreatePlane(string planeName, Vector2 size, string sortingLayer, int order)
    {
        var plane = new GameObject(planeName);
        plane.transform.SetParent(transform, false);
        plane.transform.localScale = new Vector3(size.x, size.y, 1f);
        return VfxMesh.Mount(plane, VfxMesh.UnitQuad, silk, order, sortingLayer);
    }
}
