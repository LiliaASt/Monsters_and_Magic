using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private float maxOffset = 2f;

    [Tooltip("Vertical look offset for the tilted 2.5D camera: distance * tan(pitch). Keeps the hero at screen center.")]
    [SerializeField] private float lookHeightOffset = 0f;

    [SerializeField, Min(.1f)] private float portraitSize = 7.7f;
    [SerializeField, Min(.1f)] private float landscapeSize = 7.1f;

    private Camera view;
    private Vector3 velocity;
    private float fittedAspect;

    private void Awake()
    {
        view = GetComponent<Camera>();
        FitView();
    }

    private void Start()
    {
        if (target != null)
            transform.position = GetDestination();
    }

    private void LateUpdate()
    {
        FitView();
        if (target == null)
            return;

        Vector3 destination = GetDestination();
        transform.position = Vector3.SmoothDamp(transform.position, destination, ref velocity, smoothTime);

        // The leash must measure drift from the desired look point
        // (hero + tilt offset), not from the hero itself - otherwise it
        // cancels the offset and pushes the hero off-screen.
        Vector3 toDesired = destination - transform.position;
        toDesired.z = 0f;

        if (toDesired.magnitude > maxOffset)
        {
            Vector3 correction = toDesired - toDesired.normalized * maxOffset;
            transform.position += correction;
        }
    }

    private void FitView()
    {
        float aspect = view.aspect;
        if (view.orthographic && !Mathf.Approximately(fittedAspect, aspect))
        {
            fittedAspect = aspect;
            view.orthographicSize = SizeForAspect(aspect);
        }
    }

    internal float SizeForAspect(float aspect) =>
        Mathf.Lerp(portraitSize, landscapeSize, Mathf.InverseLerp(.6f, 1.5f, aspect));

    private Vector3 GetDestination()
    {
        Vector3 destination = target.position;
        destination.y += lookHeightOffset;
        destination.z = transform.position.z;
        return destination;
    }
}
