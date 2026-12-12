using UnityEngine;

internal sealed class FlankMotion
{
    private enum Phase { Ready, Withdrawing, Returning }

    private readonly float speed;
    private readonly float padding;
    private Phase phase;
    private float remainingTime;

    public bool IsActive => phase != Phase.Ready;
    public bool IsWithdrawing => phase == Phase.Withdrawing;
    public Vector2 Destination { get; private set; }

    public FlankMotion(EnemySidestepSettings settings)
    {
        speed = Mathf.Max(.1f, settings.speed);
        padding = Mathf.Clamp(settings.offscreenPadding, .03f, .25f);
    }

    public bool TryStart(Vector2 position, Vector2 targetPosition, Camera camera)
    {
        if (camera == null)
            return false;

        Vector3 viewport = camera.WorldToViewportPoint(position);
        if (viewport.z <= 0f || viewport.x is <= 0f or >= 1f || viewport.y is <= 0f or >= 1f)
            return false;

        Vector2 offset = targetPosition - position;
        bool targetBlocksLane = Mathf.Abs(offset.y) < 1f && offset.sqrMagnitude < 16f && Mathf.Abs(offset.x) > .05f;
        bool goLeft = targetBlocksLane ? offset.x > 0f : Random.value < .5f;
        float edge = goLeft ? -padding : 1f + padding;
        Vector3 exit = camera.ViewportToWorldPoint(new Vector3(edge, viewport.y, viewport.z));
        Destination = new Vector2(exit.x, position.y);
        phase = Phase.Withdrawing;
        remainingTime = Mathf.Abs(exit.x - position.x) / speed + 1.25f;
        return true;
    }

    public bool Advance(Vector2 position, Vector2 targetPosition, float seconds, out Vector2 velocity)
    {
        velocity = Vector2.zero;
        Vector2 toTarget = targetPosition - position;
        remainingTime -= seconds;
        if (IsWithdrawing)
        {
            Vector2 remaining = Destination - position;
            if (remainingTime > 0f && remaining.sqrMagnitude > .025f * .025f)
            {
                velocity = Vector2.ClampMagnitude(remaining / seconds, speed);
                return true;
            }

            phase = Phase.Returning;
            remainingTime = toTarget.magnitude / speed + 1.6f;
        }

        if (phase == Phase.Returning && remainingTime > 0f && toTarget.sqrMagnitude > 1f)
        {
            velocity = toTarget.normalized * speed;
            return true;
        }

        Reset();
        return false;
    }

    public void Reset() => phase = Phase.Ready;
}
