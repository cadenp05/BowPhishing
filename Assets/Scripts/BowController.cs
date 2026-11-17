
using UnityEngine;

public class BowController : MonoBehaviour
{
    [Header("Aiming")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform bowPivot;
    [SerializeField] private Transform arrowSpawnPoint;

    [Header("Arrow")]
    [SerializeField] private Arrow arrowPrefab;

    [Header("Charging")]
    [SerializeField] private float maxChargeTime = 1.5f;
    [SerializeField] private float minArrowSpeed = 8f;
    [SerializeField] private float maxArrowSpeed = 30f;

    [Header("Cooldown")]
    [SerializeField] private float shotCooldown = 0.5f;

    private float nextAllowedShotTime = 0f;

    private float currentChargeTime = 0f;
    private bool isCharging = false;
    private Vector2 aimDirection = Vector2.right;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        AimBow();
        HandleCharging();
    }

    private void AimBow()
    {
        if (mainCamera == null || bowPivot == null)
            return;

        // Get mouse position on the XY gameplay plane.
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.forward, bowPivot.position);

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 mouseWorld = ray.GetPoint(distance);

        Vector2 direction = mouseWorld - bowPivot.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        aimDirection = direction.normalized;

        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x)
                      * Mathf.Rad2Deg;

        bowPivot.rotation = Quaternion.Euler(0f, 0f, angle);
    }


    private void HandleCharging()
    {
        // Start charging only when the cooldown has finished.
        if (Input.GetMouseButtonDown(0) &&
            Time.time >= nextAllowedShotTime)
        {
            isCharging = true;
            currentChargeTime = 0f;
        }

        // Continue charging while holding left-click.
        if (isCharging && Input.GetMouseButton(0))
        {
            currentChargeTime += Time.deltaTime;

            currentChargeTime = Mathf.Min(
                currentChargeTime,
                maxChargeTime
            );
        }

        // Release the arrow and begin the cooldown.
        if (isCharging && Input.GetMouseButtonUp(0))
        {
            FireArrow();

            isCharging = false;
            currentChargeTime = 0f;

            nextAllowedShotTime = Time.time + shotCooldown;
        }
    }


    private void FireArrow()
    {
        if (arrowPrefab == null || arrowSpawnPoint == null)
            return;

        float chargePercent = Mathf.Clamp01(
            currentChargeTime / Mathf.Max(maxChargeTime, 0.01f)
        );

        float arrowSpeed = Mathf.Lerp(
            minArrowSpeed,
            maxArrowSpeed,
            chargePercent
        );

        Arrow arrow = Instantiate(
            arrowPrefab,
            arrowSpawnPoint.position,
            bowPivot.rotation
        );


        Collider2D[] playerColliders =
        GetComponentsInChildren<Collider2D>();

        Collider2D[] arrowColliders =
            arrow.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D arrowCollider in arrowColliders)
        {
            foreach (Collider2D playerCollider in playerColliders)
            {
                Physics2D.IgnoreCollision(
                    arrowCollider,
                    playerCollider
                );
            }
        }

        arrow.Launch(aimDirection, arrowSpeed);

        Debug.Log(
            $"Arrow fired! Charge: {chargePercent:P0}, Speed: {arrowSpeed:F1}"
        );
    }
}
