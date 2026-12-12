using UnityEngine;

internal struct SpriteFrameCursor
{
    private float position;

    public int Frame => Mathf.FloorToInt(position);

    public void Seek(float frame = 0f) => position = frame;

    public void Advance(float seconds, float framesPerSecond) =>
        position += seconds * framesPerSecond;

    public void Wrap(int frameCount) => position = Mathf.Repeat(position, frameCount);

    public int GetFrame(int frameCount, bool loop) =>
        loop ? Frame % frameCount : Mathf.Min(Frame, frameCount - 1);
}
