using UnityEngine;

[DisallowMultipleComponent]
public sealed class StunOrbitVfx : MonoBehaviour
{
    [SerializeField] private Transform[] stars = System.Array.Empty<Transform>();
    [SerializeField] private Vector2 radius = new(.28f, .075f);
    [SerializeField, Min(0f)] private float degreesPerSecond = 255f;

    private float rotation;

    private void OnEnable()
    {
        rotation = 0f;
        Present();
    }

    private void Update()
    {
        rotation = Mathf.Repeat(rotation + degreesPerSecond * Time.deltaTime, 360f);
        Present();
    }

    private void Present()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = rotation + i * 360f / stars.Length;
            float orbit = angle * Mathf.Deg2Rad;
            float depth = Mathf.Sin(orbit);
            Transform star = stars[i];
            star.SetLocalPositionAndRotation(
                new Vector3(Mathf.Cos(orbit) * radius.x, depth * radius.y, 0f),
                Quaternion.Euler(0f, 0f, -angle * .24f));
            star.localScale = Vector3.one * Mathf.Lerp(.11f, .18f, .5f - depth * .5f);
        }
    }
}
