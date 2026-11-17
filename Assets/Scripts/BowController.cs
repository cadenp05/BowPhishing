
using UnityEngine;

public class BowController : MonoBehaviour
{
    [Header("Aiming")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform bowPivot;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        AimBow();
    }

    private void AimBow()
    {
        if (mainCamera == null || bowPivot == null)
            return;

        // Get the mouse position in screen coordinates.
        Vector3 mouseScreenPos = Input.mousePosition;

        // Find the mouse position on the bow's XY plane.
        Ray ray = mainCamera.ScreenPointToRay(mouseScreenPos);
        Plane aimPlane = new Plane(Vector3.forward, bowPivot.position);

        if (!aimPlane.Raycast(ray, out float distance))
            return;

        Vector3 mouseWorldPos = ray.GetPoint(distance);

        // Calculate direction from bow to mouse.
        Vector2 direction = mouseWorldPos - bowPivot.position;

        // Convert direction into an angle (in degrees).
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Rotate the bow around the Z axis.
        bowPivot.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
