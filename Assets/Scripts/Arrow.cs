using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    [SerializeField] private float lifetime = 8f;
    [SerializeField] private LayerMask interactionLayers;

    private Rigidbody2D rb;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, float speed)
    {
        rb.velocity = direction.normalized * speed;

        // Destroy the arrow after a few seconds.
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (hasHit)
            return;

        // Rotate the arrow to follow its flight direction.
        Vector2 velocity = rb.velocity;

        if (velocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x)
                          * Mathf.Rad2Deg;

            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Check if the collision is within a layer that should do collisions
        if ((interactionLayers.value & (1 << collision.gameObject.layer)) > 0)
        {
            if (hasHit)
            return;

            hasHit = true;

            // Stop the arrow when it hits something.
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
            
            // Destroy the arrow if it hits a fish so it doesn't float in the air
            if (collision.gameObject.CompareTag("Fish"))
            {
                Destroy(gameObject);
            }
        }
    }
}
