using UnityEngine;

internal sealed class EnemyAttackWarning
{
    private readonly GameObject root;
    private readonly GroundTelegraph marker;
    private AttackTelegraphShape? lastShape;
    private float lastExtent;
    private float lastAperture;

    public EnemyAttackWarning(Material material)
    {
        root = new GameObject("Enemy attack warning");
        root.SetActive(false);
        marker = new GroundTelegraph(root, material);
    }

    public void Show(AttackTelegraph telegraph)
    {
        Vector2 start = telegraph.Origin;
        Vector2 direction = telegraph.Direction;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        root.transform.SetPositionAndRotation(new Vector3(start.x, start.y, -.02f), Quaternion.Euler(0, 0, angle));

        if (lastShape != telegraph.Shape)
        {
            root.name = telegraph.Shape switch
            {
                AttackTelegraphShape.Sector => "Fire cone warning",
                AttackTelegraphShape.RamStrip => "Ram warning",
                _ => "Sprint warning"
            };
        }

        if (lastShape != telegraph.Shape || !Mathf.Approximately(telegraph.Extent, lastExtent) ||
            !Mathf.Approximately(telegraph.Aperture, lastAperture))
        {
            if (telegraph.Shape == AttackTelegraphShape.Sector)
                marker.SetSector(telegraph.Extent, telegraph.Aperture);
            else
                marker.SetStrip(telegraph.Extent, telegraph.Aperture);

            lastShape = telegraph.Shape;
            lastExtent = telegraph.Extent;
            lastAperture = telegraph.Aperture;
        }

        marker.SetProgress(telegraph.Progress);
        if (!root.activeSelf)
            root.SetActive(true);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }

    public void Dispose()
    {
        Hide();
        Object.Destroy(root);
    }
}
