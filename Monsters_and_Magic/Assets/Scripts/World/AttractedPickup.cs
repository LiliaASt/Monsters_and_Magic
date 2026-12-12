using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public abstract class AttractedPickup : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float magnetRadius = 6.5f;
    [SerializeField] private float magnetStrength = 26f;
    [Tooltip("Inside this radius the attraction stops and the pickup waits for contact.")]
    [SerializeField] private float deadZoneRadius = 0.35f;
    [SerializeField] private float maxSpeed = 12f;

    private float height;
    private float verticalVelocity;
    private HeroActor hero;
    private Rigidbody2D body;
    private bool collected;
    private bool sweeping;
    private Vector2 sweepOrigin;

    protected Transform Visual => visual;

    public void Scatter()
    {
        Scatter(Random.insideUnitCircle.normalized, Random.Range(1.5f, 3.5f));
    }

    public void Scatter(Vector2 direction, float force)
    {
        body.AddForce(direction * force, ForceMode2D.Impulse);
        height = 0.9f;
        verticalVelocity = 3.2f;
    }

    protected void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hero = HeroActor.Instance;
    }

    protected void Update()
    {
        float dt = Time.deltaTime;

        // The visual bounces while the body stays on the gameplay plane.
        verticalVelocity -= 14f * dt;
        height += verticalVelocity * dt;

        if (height <= 0f)
        {
            height = 0f;
            verticalVelocity = -verticalVelocity * 0.45f;
            if (Mathf.Abs(verticalVelocity) < 0.9f)
                verticalVelocity = 0f;
        }

        if (visual != null)
            visual.localPosition = new Vector3(0f, height, 0f);
    }

    protected void FixedUpdate()
    {
        if (sweeping || collected)
            return;

        if (hero == null)
            hero = HeroActor.Instance;

        if (hero == null || hero.Health == null || hero.IsDead)
            return;

        Vector2 toHero = (Vector2)hero.transform.position - body.position;
        float distance = toHero.magnitude;
        if (distance <= magnetRadius && distance > deadZoneRadius)
        {
            float falloff = magnetRadius * magnetRadius / Mathf.Max(distance * distance, 1f);
            body.AddForce(toHero.normalized * (magnetStrength * falloff));
        }

        if (body.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
            body.linearVelocity = body.linearVelocity.normalized * maxSpeed;
    }

    protected void OnTriggerEnter2D(Collider2D other)
    {
        if (!sweeping && !collected)
            Collect(other.GetComponentInParent<HeroActor>());
    }

    internal bool BeginWaveSweep()
    {
        if (collected)
            return false;

        sweeping = true;
        sweepOrigin = body.position;
        body.linearVelocity = Vector2.zero;
        return true;
    }

    internal void FollowWaveSweep(Vector2 target, float progress)
    {
        Vector2 position = Vector2.Lerp(sweepOrigin, target, progress);
        body.position = position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    internal void FinishWaveSweep(HeroActor collector)
    {
        sweeping = false;
        Collect(collector);
    }

    internal void CancelWaveSweep() => sweeping = false;

    private void Collect(HeroActor collector)
    {
        if (collected || collector == null || collector.Health == null || collector.IsDead)
            return;

        collected = true;
        if (TryCollect(collector))
            Destroy(gameObject);
        else
            collected = false;
    }

    protected abstract bool TryCollect(HeroActor hero);
}
