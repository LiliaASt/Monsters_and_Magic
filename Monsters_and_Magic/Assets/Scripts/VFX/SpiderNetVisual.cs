using UnityEngine;

[DisallowMultipleComponent]
public sealed class SpiderNetVisual : MonoBehaviour
{
    private static readonly int CastAge = Shader.PropertyToID("_CastAge");
    private static readonly int TravelDirection = Shader.PropertyToID("_TravelDirection");

    [SerializeField] private Material silk;
    [SerializeField] private Mesh mesh;

    private MeshRenderer silkRenderer;
    private MaterialPropertyBlock flightProperties;
    private Camera view;
    private float age;

    private void Awake()
    {
        Mesh silkMesh = mesh != null ? mesh : Resources.Load<Mesh>("SpiderSilk");
        silkRenderer = VfxMesh.Mount(gameObject, silkMesh, silk, 16, "VFX");
        flightProperties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        view = Camera.main;
        age = 0f;
        Present();
    }

    private void LateUpdate()
    {
        age += Time.deltaTime;
        Present();
    }

    private void Present()
    {
        if (view != null)
            transform.rotation = view.transform.rotation;

        Vector3 heading = transform.parent != null ? transform.parent.right : Vector3.right;
        flightProperties.SetFloat(CastAge, age);
        flightProperties.SetVector(TravelDirection, transform.InverseTransformDirection(heading));
        silkRenderer.SetPropertyBlock(flightProperties);
    }
}
