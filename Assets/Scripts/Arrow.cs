using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    [SerializeField] private float lifetime = 8f;
    [SerializeField] private LayerMask interactionLayers;

    [Header("Audio")]
    [SerializeField] private AudioClip hitFishSound;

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
            if (collision.gameObject.CompareTag("LargeFish"))
            {
                ScoreCounter.score += 250;
                AudioManager.instance.PlaySound(hitFishSound, collision.gameObject.transform, 0.4f, true);
                Destroy(gameObject);
            }

            if (collision.gameObject.CompareTag("MedFish"))
            {
                ScoreCounter.score += 500;
                AudioManager.instance.PlaySound(hitFishSound, collision.gameObject.transform, 0.35f, true);
                Destroy(gameObject);
            }

            if (collision.gameObject.CompareTag("SmallFish"))
            {
                ScoreCounter.score += 1000;
                AudioManager.instance.PlaySound(hitFishSound, collision.gameObject.transform, 0.3f, true);
                Destroy(gameObject);
            }
            
            HighScore.TRY_SET_HIGH_SCORE(ScoreCounter.score);
        }
    }
}
