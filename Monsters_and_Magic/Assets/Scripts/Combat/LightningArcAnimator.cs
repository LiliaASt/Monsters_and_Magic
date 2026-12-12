using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps a chain-lightning arc alive: re-randomizes the jagged discharge
/// every few frames and spawns short branch forks off the main line, the way
/// real lightning flickers instead of hanging in the air as a static zigzag.
/// The attack only needs to call Initialize with both endpoints.
/// </summary>
public class LightningArcAnimator : MonoBehaviour
{
    private const int BranchCount = 1;
    private static readonly System.Func<float> SampleRandom = () => Random.value;

    private LineRenderer core;
    private LineRenderer glow;
    private LineRenderer glowOuter;
    private readonly LineRenderer[] branchCores = new LineRenderer[BranchCount];
    private readonly LineRenderer[] branchGlows = new LineRenderer[BranchCount];

    private Vector3 from;
    private Vector3 to;
    private Vector3[] points = new Vector3[12];
    private Vector3[] branch = new Vector3[4];
    private float jitter = 0.18f;
    private float timer;

    public void Initialize(Vector3 start, Vector3 end, int segmentCount, float arcJitter)
    {
        from = start;
        to = end;
        int segments = Mathf.Max(3, segmentCount);
        int branchSegments = Mathf.Max(3, segments / 3);
        if (points.Length != segments)
            points = new Vector3[segments];
        if (branch.Length != branchSegments)
            branch = new Vector3[branchSegments];
        jitter = arcJitter;
        CacheLines();
        Regenerate();
    }

    private void Awake()
    {
        CacheLines();
    }

    private void CacheLines()
    {
        if (core != null)
            return;

        LineRenderer[] lines = GetComponentsInChildren<LineRenderer>(true);
        List<LineRenderer> branchCoreList = new List<LineRenderer>();
        List<LineRenderer> branchGlowList = new List<LineRenderer>();

        foreach (LineRenderer line in lines)
        {
            if (line.name == "Glow")
                glow = line;
            else if (line.name == "GlowOuter")
                glowOuter = line;
            else if (line.name.StartsWith("BranchCore"))
                branchCoreList.Add(line);
            else if (line.name.StartsWith("BranchGlow"))
                branchGlowList.Add(line);
            else
                core = line;
        }

        for (int i = 0; i < BranchCount; i++)
        {
            if (i < branchCoreList.Count)
                branchCores[i] = branchCoreList[i];
            if (i < branchGlowList.Count)
                branchGlows[i] = branchGlowList[i];
        }
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f)
            return;

        Regenerate();
        // Irregular flicker cadence: real discharges stutter instead of ticking.
        timer = 0.05f * Random.Range(0.6f, 1.4f);
    }

    private void Regenerate()
    {
        DischargeLine.Fill(points, from, to, jitter, SampleRandom, -.3f);
        int segments = points.Length;
        float distance = Vector3.Distance(from, to);
        float tiles = Mathf.Max(1f, distance * 0.9f);
        // Wider brightness swings make the arc read as superheated plasma
        // rather than a painted line.
        float intensity = Random.Range(0.6f, 1.1f);

        ApplyPoints(core, points, tiles, intensity);
        // The core thickness stutters but never grows past the base width -
        // a fat pale line kills the electric read.
        if (core != null)
            core.widthMultiplier = Random.Range(0.7f, 1f);
        ApplyPoints(glow, points, tiles, intensity);
        // The outer halo flickers independently of the tight glow, the way
        // an ionized sheath lags behind the discharge itself.
        ApplyPoints(glowOuter, points, tiles, intensity * Random.Range(0.7f, 1.05f));

        for (int i = 0; i < BranchCount; i++)
        {
            // Branches fork from the middle section of the main arc and reach
            // roughly a third of the remaining length, offset to either side.
            int anchor = Random.Range(segments / 3, Mathf.Max(segments / 3 + 1, (segments * 2) / 3));
            Vector3 origin = points[Mathf.Clamp(anchor, 0, points.Length - 1)];
            float side = (i % 2 == 0) ? 1f : -1f;
            float length = distance * Random.Range(0.12f, 0.24f);
            Vector3 direction = (to - from).normalized;
            Vector2 fork = (Vector2)(direction * Random.Range(0.3f, 0.7f)
                + (Vector3)(Perpendicular(direction) * side * Random.Range(0.6f, 1f))).normalized;

            DischargeLine.Fill(branch, origin, origin + (Vector3)(fork * length), jitter * .6f, SampleRandom, -.3f);

            float branchTiles = Mathf.Max(1f, length * 0.9f);
            float branchIntensity = intensity * Random.Range(0.45f, 0.75f);

            if (branchCores[i] != null)
                ApplyPoints(branchCores[i], branch, branchTiles, branchIntensity);
            if (branchGlows[i] != null)
                ApplyPoints(branchGlows[i], branch, branchTiles, branchIntensity);
        }
    }

    private static void ApplyPoints(LineRenderer line, Vector3[] points, float tiles, float intensity)
    {
        if (line == null)
            return;

        line.textureScale = new Vector2(tiles, 1f);
        DischargeLine.Apply(line, points, new Color(1f, 1f, 1f, intensity),
            new Color(1f, 1f, 1f, intensity * .7f));
    }

    private static Vector2 Perpendicular(Vector2 direction)
    {
        return new Vector2(-direction.y, direction.x);
    }
}
