using UnityEngine;

public class BowController : MonoBehaviour
{
    [Header("Aiming")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform bowPivot;
    [SerializeField] private Transform arrowSpawnPoint;

    [Header("Arrow")]
    [SerializeField] private Arrow arrowPrefab;

    [Header("Draw Visuals")]
    [SerializeField] private LineRenderer bowString;
    [SerializeField] private Vector3 stringTopTipLocal = new Vector3(0.068f, 2.5f, 0f);
    [SerializeField] private Vector3 stringCenterRestLocal = new Vector3(0.068f, 0f, 0f);
    [SerializeField] private Vector3 stringBottomTipLocal = new Vector3(0.068f, -2.5f, 0f);
    [SerializeField] private float stringMaxPullDistance = 0.8f;
    [SerializeField] private Transform handTransform;
    [SerializeField] private float handMaxPullDistance = 0.4f;

    [Header("Trajectory Preview")]
    [SerializeField] private LineRenderer trajectoryLine;
    [SerializeField] private int trajectoryPoints = 24;
    [SerializeField] private float timeStep = 0.04f;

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

    private Vector3 handRestLocalPos;
    private Vector3 arrowSpawnRestLocalPos;
    private Arrow drawnArrow;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (handTransform != null)
            handRestLocalPos = handTransform.localPosition;

        if (arrowSpawnPoint != null)
            arrowSpawnRestLocalPos = arrowSpawnPoint.localPosition;

        SetupString();
        UpdateDrawVisuals(0f);
        ClearTrajectory();
    }

    private void SetupString()
    {
        if (bowString == null)
            return;

        bowString.useWorldSpace = false;
        bowString.positionCount = 3;
        bowString.SetPosition(0, stringTopTipLocal);
        bowString.SetPosition(1, stringCenterRestLocal);
        bowString.SetPosition(2, stringBottomTipLocal);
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

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.forward, bowPivot.position);

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 mouseWorld = ray.GetPoint(distance);
        Vector2 direction = mouseWorld - bowPivot.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        aimDirection = direction.normalized;
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        bowPivot.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void HandleCharging()
    {
        if (Input.GetMouseButtonDown(0) && Time.time >= nextAllowedShotTime)
        {
            isCharging = true;
            currentChargeTime = 0f;
            SpawnDrawnArrow();
            UpdateTrajectory(0f);
        }

        if (isCharging && Input.GetMouseButton(0))
        {
            currentChargeTime = Mathf.Min(currentChargeTime + Time.deltaTime, maxChargeTime);
            float chargePercent = GetChargePercent();
            UpdateDrawVisuals(chargePercent);
            SyncDrawnArrow();
            UpdateTrajectory(chargePercent);
        }

        if (isCharging && Input.GetMouseButtonUp(0))
        {
            float chargePercent = GetChargePercent();
            ReleaseDrawnArrow(chargePercent);

            isCharging = false;
            currentChargeTime = 0f;
            nextAllowedShotTime = Time.time + shotCooldown;

            ResetDrawVisuals();
            ClearTrajectory();
        }
    }

    private float GetChargePercent()
    {
        return Mathf.Clamp01(currentChargeTime / Mathf.Max(maxChargeTime, 0.01f));
    }

    private void SpawnDrawnArrow()
    {
        if (arrowPrefab == null || arrowSpawnPoint == null)
            return;

        if (drawnArrow != null)
            Destroy(drawnArrow.gameObject);

        arrowSpawnPoint.localPosition = arrowSpawnRestLocalPos;
        drawnArrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, bowPivot.rotation);

        // Prevent arrow physics/collisions from interfering while nocked in hand.
        Rigidbody2D arrowRb = drawnArrow.GetComponent<Rigidbody2D>();
        if (arrowRb != null)
        {
            arrowRb.velocity = Vector2.zero;
            arrowRb.angularVelocity = 0f;
            arrowRb.simulated = false;
        }

        SetArrowCollidersEnabled(drawnArrow, false);
        SyncDrawnArrow();
    }

    private void SyncDrawnArrow()
    {
        if (drawnArrow == null || arrowSpawnPoint == null)
            return;

        drawnArrow.transform.position = arrowSpawnPoint.position;
        drawnArrow.transform.rotation = bowPivot.rotation;
    }
    private float GetArrowGravityScale()
    {
        if (arrowPrefab == null)
            return 1f;

        Rigidbody2D prefabRb = arrowPrefab.GetComponent<Rigidbody2D>();
        return prefabRb != null ? prefabRb.gravityScale : 1f;
    }

    private void UpdateTrajectory(float chargePercent)
    {
        if (trajectoryLine == null || arrowSpawnPoint == null)
            return;

        trajectoryLine.enabled = true;
        trajectoryLine.useWorldSpace = true;

        float arrowSpeed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, chargePercent);
        Vector2 startPos = arrowSpawnPoint.position;
        Vector2 initialVelocity = aimDirection.normalized * arrowSpeed;
        Vector2 gravity = Physics2D.gravity * GetArrowGravityScale();

        int count = Mathf.Max(2, trajectoryPoints);
        trajectoryLine.positionCount = count;

        float totalLength = 0f;
        Vector3 prevPos = startPos;

        float zPos = arrowSpawnPoint.position.z;
        for (int i = 0; i < count; i++)
        {
            float t = i * timeStep;
            Vector2 pos2D = startPos + initialVelocity * t + 0.5f * gravity * (t * t);
            Vector3 pos3D = new Vector3(pos2D.x, pos2D.y, zPos);
            trajectoryLine.SetPosition(i, pos3D);

            if (i > 0)
                totalLength += Vector3.Distance(prevPos, pos3D);

            prevPos = pos3D;
        }
    }

private void ClearTrajectory()
{
    if (trajectoryLine == null)
        return;

    trajectoryLine.positionCount = 0;
    trajectoryLine.enabled = false;
}
    private void ReleaseDrawnArrow(float chargePercent)
    {
        if (drawnArrow == null)
        {
            FireFallbackArrow(chargePercent);
            return;
        }

        float arrowSpeed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, chargePercent);

        Rigidbody2D arrowRb = drawnArrow.GetComponent<Rigidbody2D>();
        if (arrowRb != null)
        {
            arrowRb.simulated = true;
        }

        SetArrowCollidersEnabled(drawnArrow, true);
        IgnorePlayerCollisions(drawnArrow);

        drawnArrow.Launch(aimDirection, arrowSpeed);
        drawnArrow = null;

        Debug.Log($"Arrow fired! Charge: {chargePercent:P0}, Speed: {arrowSpeed:F1}");
    }

    private void FireFallbackArrow(float chargePercent)
    {
        if (arrowPrefab == null || arrowSpawnPoint == null)
            return;

        float arrowSpeed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, chargePercent);
        Arrow arrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, bowPivot.rotation);
        IgnorePlayerCollisions(arrow);
        arrow.Launch(aimDirection, arrowSpeed);
    }

    private void SetArrowCollidersEnabled(Arrow arrow, bool enabled)
    {
        Collider2D[] arrowColliders = arrow.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in arrowColliders)
        {
            col.enabled = enabled;
        }
    }

    private void IgnorePlayerCollisions(Arrow arrow)
    {
        Collider2D[] playerColliders = GetComponentsInChildren<Collider2D>();
        Collider2D[] arrowColliders = arrow.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D arrowCollider in arrowColliders)
        {
            foreach (Collider2D playerCollider in playerColliders)
            {
                Physics2D.IgnoreCollision(arrowCollider, playerCollider);
            }
        }
    }

    private void UpdateDrawVisuals(float chargePercent)
    {
        Vector3 stringOffset = Vector3.left * (stringMaxPullDistance * chargePercent);
        Vector3 handOffset = Vector3.left * (handMaxPullDistance * chargePercent);

        if (bowString != null && bowString.positionCount >= 3)
        {
            bowString.SetPosition(0, stringTopTipLocal);
            bowString.SetPosition(1, stringCenterRestLocal + stringOffset);
            bowString.SetPosition(2, stringBottomTipLocal);
        }

        if (handTransform != null)
        {
            handTransform.localPosition = handRestLocalPos + handOffset;
        }

        if (arrowSpawnPoint != null)
        {
            arrowSpawnPoint.localPosition = arrowSpawnRestLocalPos + handOffset;
        }
    }

    private void ResetDrawVisuals()
    {
        UpdateDrawVisuals(0f);
    }
}