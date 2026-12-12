using UnityEngine;

internal static class ActorVisual
{
    public static SpriteRenderer FindSprite(Transform actor, bool includeInactive = false)
    {
        Transform visual = actor.Find("Visual");
        return visual?.GetComponentInChildren<SpriteRenderer>(includeInactive)
            ?? actor.GetComponentInChildren<SpriteRenderer>(includeInactive);
    }
}
