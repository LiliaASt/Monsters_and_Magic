using UnityEngine;

public sealed class StatusDischargeVfx : MonoBehaviour
{
    [SerializeField] private LineRenderer[] arcs;
    [SerializeField, Min(0f)] private float lifetime;
    [SerializeField, Range(.1f, 1f)] private float brightness = .6f;
    [SerializeField, Range(.1f, 1f)] private float reach = .55f;

    private readonly Vector3[] points = new Vector3[6];
    private System.Random variation;
    private System.Func<float> sampleRandom;
    private float elapsed;
    private float nextFlicker;

    private void Awake()
    {
        variation = new System.Random(GetInstanceID());
        sampleRandom = () => (float)variation.NextDouble();
        Flicker();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (lifetime > 0f && elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (elapsed >= nextFlicker)
            Flicker();
    }

    private void Flicker()
    {
        foreach (LineRenderer arc in arcs)
        {
            float angle = RandomRange(0f, Mathf.PI * 2f);
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            var side = new Vector3(-direction.y, direction.x, 0);
            float spread = reach * RandomRange(.64f, 1f);
            Vector3 center = side * RandomRange(-.16f, .16f);

            Vector3 half = direction * (spread * .5f);
            DischargeLine.Fill(points, center - half, center + half, .085f, sampleRandom);
            var color = new Color(.73f, .86f, 1f, brightness * RandomRange(.62f, 1f));
            DischargeLine.Apply(arc, points, color, new Color(color.r, color.g, color.b, color.a * .72f));
        }

        nextFlicker = elapsed + RandomRange(.04f, .085f);
    }

    private float RandomRange(float min, float max)
    {
        return Mathf.Lerp(min, max, sampleRandom());
    }
}
