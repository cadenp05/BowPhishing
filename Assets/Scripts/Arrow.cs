using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    public ScoreCounter scoreCounter;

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

    private void Start(){
        GameObject scoreArrow = GameObject.Find("ScoreCounter");
        scoreCounter = scoreArrow.GetComponent<ScoreCounter>();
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
                Destroy(gameObject);
                scoreCounter.score += 250;
            }

            if (collision.gameObject.CompareTag("MedFish"))
            {
                Destroy(gameObject);
                scoreCounter.score += 500;
            }

            if (collision.gameObject.CompareTag("SmallFish"))
            {
                Destroy(gameObject);
                scoreCounter.score += 1000;
            }
            
            HighScore.TRY_SET_HIGH_SCORE(scoreCounter.score);
        }
    }
}
