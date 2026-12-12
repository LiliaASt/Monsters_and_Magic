using UnityEngine;

[DefaultExecutionOrder(50)]
public sealed class MenuParallaxDecor : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField, Range(-.5f, 1f)] private float cameraFollow;

    private Vector3 origin;

    private void Awake() => origin = transform.position;

    private void LateUpdate()
    {
        Vector3 position = origin;
        position.x += viewCamera.transform.position.x * cameraFollow;
        transform.position = position;
    }
}
