using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class TavernBackdrop : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private Transform previewFloor;
    [SerializeField, Range(0f, 1f)] private float paintedFloor = .24f;
    [SerializeField, Range(0f, 1f)] private float horizontalFocus = .5f;

    private Vector2 artSize;
    private float appliedAspect;

    private void Awake() => artSize = GetComponent<SpriteRenderer>().sprite.bounds.size;

    private void LateUpdate()
    {
        float aspect = viewCamera.aspect;
        if (Mathf.Approximately(appliedAspect, aspect))
            return;

        appliedAspect = aspect;
        float viewHeight = viewCamera.orthographicSize * 2f;
        float viewWidth = viewHeight * aspect;
        float scale = Mathf.Max(viewHeight / artSize.y, viewWidth / artSize.x);
        float halfHeight = artSize.y * scale * .5f;
        Vector3 cameraPosition = viewCamera.transform.position;
        float centerY = previewFloor.position.y - (paintedFloor - .5f) * halfHeight * 2f;
        float extraHeight = Mathf.Max(0f, halfHeight - viewHeight * .5f);
        float extraWidth = Mathf.Max(0f, (artSize.x * scale - viewWidth) * .5f);
        var position = transform.position;
        position.x = cameraPosition.x + Mathf.Lerp(extraWidth, -extraWidth, horizontalFocus);
        position.y = Mathf.Clamp(centerY, cameraPosition.y - extraHeight, cameraPosition.y + extraHeight);
        transform.position = position;
        transform.localScale = Vector3.one * scale;
    }
}
