using UnityEngine;

/// <summary>
/// Single runtime driver for combat VFX prefabs. Effects are plain prefabs
/// referenced from attack/enemy configs; this component only owns lifetime:
/// one-shot effects self-destruct when their particles finish. An attached
/// looping effect stays alive for its owner to reuse or release.
/// </summary>
[DisallowMultipleComponent]
public class VfxEffect : MonoBehaviour
{
    [Tooltip("Looping effects stay alive after emission stops so their owner can reuse them.")]
    public bool loop;

    private ParticleSystem[] particles;
    private float fixedLifetime = -1f;
    private ParticleSystem[] Particles => particles ??= GetComponentsInChildren<ParticleSystem>(true);

    public static VfxEffect Spawn(GameObject prefab, Vector3 position, Quaternion rotation = default)
    {
        // default(Quaternion) is (0,0,0,0) - an INVALID quaternion that turns
        // every billboard into NaN and makes the effect invisible.
        if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f)
            rotation = Quaternion.identity;

        GameObject instance = Instantiate(prefab, position, rotation);
        VfxEffect vfx = instance.GetComponent<VfxEffect>();

        if (vfx == null)
            vfx = instance.AddComponent<VfxEffect>();

        vfx.Play();
        return vfx;
    }

    /// <summary>Attaches the prefab using its existing lifetime and play-on-awake settings.</summary>
    public static GameObject Attach(GameObject prefab, Transform anchor, Vector3? worldPosition = null)
    {
        return worldPosition.HasValue
            ? Instantiate(prefab, worldPosition.Value, Quaternion.identity, anchor)
            : Instantiate(prefab, anchor, false);
    }

    /// <summary>Restarts every particle system (line renderers drive themselves).</summary>
    public void Play()
    {
        foreach (ParticleSystem particle in Particles)
            particle.Play();
    }

    /// <summary>Stops emission and lets live particles finish naturally.</summary>
    public void Stop()
    {
        foreach (ParticleSystem particle in Particles)
            particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    /// <summary>Sets a scaled lifetime for effects such as lightning arcs.</summary>
    public void ExpireAfter(float seconds)
    {
        fixedLifetime = Mathf.Max(0.01f, seconds);
    }

    private void Update()
    {
        if (fixedLifetime > 0f)
        {
            fixedLifetime -= Time.deltaTime;
            if (fixedLifetime <= 0f)
                Destroy(gameObject);
            return;
        }

        if (loop)
            return;

        // One-shot: die as soon as every particle system has finished.
        // Effects without particles need an explicit lifetime.
        foreach (ParticleSystem particle in Particles)
        {
            if (particle.IsAlive(true))
                return;
        }

        Destroy(gameObject);
    }
}
