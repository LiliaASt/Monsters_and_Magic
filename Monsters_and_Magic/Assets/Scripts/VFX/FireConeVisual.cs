using UnityEngine;

public sealed class FireConeVisual : MonoBehaviour
{
    private const int ArcSegments = 24;
    private const float BurstDuration = .53f;
    private const float FlameVisualReach = 1.08f;
    private const float FlameVisualSpread = 1.16f;
    private static readonly int BurstAge = Shader.PropertyToID("_BurstAge");
    private Mesh mesh;
    private MeshRenderer flameBody;
    private MaterialPropertyBlock flameProperties;
    private float elapsed;

    public static void ShowFlames(Vector3 origin, Vector2 heading, float radius, float halfAngle,
        Material bodyMaterial, Material emberMaterial, ParticleSystem embersPrefab)
    {
        if (bodyMaterial == null && embersPrefab == null)
            return;

        var root = new GameObject("Fire cone burst");
        float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
        root.transform.SetPositionAndRotation(origin + Vector3.back * .02f, Quaternion.Euler(0, 0, angle));
        if (bodyMaterial != null)
        {
            var visual = root.AddComponent<FireConeVisual>();
            visual.mesh = BuildFlameMesh(radius, halfAngle);
            visual.flameBody = VfxMesh.Mount(root, visual.mesh, bodyMaterial, 71, "VFX");
            visual.flameProperties = new MaterialPropertyBlock();
            visual.ApplyFlameAge();
        }

        if (embersPrefab != null)
            EmitEmbers(Instantiate(embersPrefab, root.transform, false), radius, halfAngle, emberMaterial);

        Destroy(root, BurstDuration);
    }

    private static void EmitEmbers(ParticleSystem embers, float radius, float halfAngle, Material material)
    {
        if (material != null)
            embers.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        embers.Play();

        var random = new System.Random(embers.gameObject.GetInstanceID());
        int maxParticles = embers.main.maxParticles;
        for (int i = 0; i < maxParticles; i++)
        {
            float t = (i + (float)random.NextDouble()) / maxParticles;
            float angle = (t * 2f - 1f) * Mathf.Lerp(.66f, 1.08f, (float)random.NextDouble());
            Vector3 direction = Ray(angle * halfAngle);
            float initialDistance = radius * Mathf.Lerp(.02f, .18f, (float)random.NextDouble());
            float endDistance = radius * Mathf.Lerp(.52f, 1.02f, (float)random.NextDouble());
            float life = Mathf.Lerp(.20f, .45f, (float)random.NextDouble());
            embers.Emit(new ParticleSystem.EmitParams
            {
                position = direction * initialDistance + Vector3.back * .045f,
                velocity = direction * ((endDistance - initialDistance) / life),
                startLifetime = life,
                startSize = Mathf.Lerp(.10f, .23f, (float)random.NextDouble()),
                startColor = new Color32(255, 200, 104, 220)
            }, 1);
        }
    }

    private void Update()
    {
        if (flameBody == null)
            return;

        elapsed += Time.deltaTime;
        ApplyFlameAge();
    }

    private void ApplyFlameAge()
    {
        flameProperties.SetFloat(BurstAge, Mathf.Clamp01(elapsed / BurstDuration));
        flameBody.SetPropertyBlock(flameProperties);
    }

    private static Mesh BuildFlameMesh(float radius, float halfAngle)
    {
        // The mesh extends past the damaging sector so the shader can feather both edges before it ends.
        const int rows = 4;
        int stride = ArcSegments + 1;
        var vertices = new Vector3[rows * stride];
        var coordinates = new Vector2[vertices.Length];
        var triangles = new int[(rows - 1) * ArcSegments * 6];
        int triangle = 0;
        for (int row = 0; row < rows; row++)
        {
            float depth = row / (rows - 1f) * FlameVisualReach;
            for (int side = 0; side < stride; side++)
            {
                int vertex = row * stride + side;
                float across = (side / (float)ArcSegments * 2f - 1f) * FlameVisualSpread;
                vertices[vertex] = Ray(halfAngle * across) * (depth * radius);
                coordinates[vertex] = new Vector2(depth, across);
                if (row == 0 || side == 0)
                    continue;

                triangles[triangle++] = vertex - stride - 1;
                triangles[triangle++] = vertex;
                triangles[triangle++] = vertex - stride;
                triangles[triangle++] = vertex - stride - 1;
                triangles[triangle++] = vertex - 1;
                triangles[triangle++] = vertex;
            }
        }

        return new Mesh { name = "Fire jet sector", vertices = vertices, uv = coordinates, triangles = triangles };
    }

    private void OnDestroy() => Destroy(mesh);

    private static Vector3 Ray(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0);
    }
}
