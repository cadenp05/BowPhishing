using UnityEngine;

// A spawned attacking fish. Each one jumps exactly once, then either dies or sinks away:
//   Waiting  - just spawned, holds still underwater (hidden) for a random delay
//   Jumping  - ballistic arc, either crossing to the other side or attacking the dock center
//   Falling  - just hit the player; drops straight down like a rock
//   Sinking  - landed back in the water; plunges, slows, and despawns after a short delay
// Any fish that touches the dock dies and disappears.
// For decorative fish that only bob and never jump, use AmbientFish instead.
//
// Setup:
//   Prefab:  Rigidbody2D (Dynamic, Continuous), a NON-trigger Collider2D on the same
//            object, this script.
//   Sorting: put the sprite BEHIND the water (lower Order in Layer than the water sprite)
//            so the water hides the fish whenever it's below the surface.
//   Tags:    water trigger colliders = "Water", dock collider = dockTag (default "Ground"),
//            player = "Player".
//   Layers:  put the prefab on a "Fish" layer, then in Project Settings > Physics 2D >
//            Layer Collision Matrix, untick Fish x Fish so fish pass through each other.
//   Spawn points sit below the water surface, clear of the dock's collider.
[RequireComponent(typeof(Rigidbody2D))]
public class Fish : MonoBehaviour
{
    enum State { Waiting, Jumping, Falling, Sinking }

    [Header("Back in the water")]
    // How quickly the water slows a landing fish. Lower = it plunges deeper.
    [SerializeField] float waterDrag = 4f;
    // Speed it settles to while sinking out of sight.
    [SerializeField] float sinkSpeed = 2f;
    // Seconds after entering the water before it's removed. Long enough to be fully
    // underwater (and hidden), short enough that sunk fish don't pile up off-screen.
    [SerializeField] float despawnDelay = 1.5f;

    [Header("Push")]
    // Upward part of the shove relative to sideways. A little lift breaks the player's
    // contact with the dock, so friction doesn't eat most of the push.
    [SerializeField] float pushLift = 0.3f;
    // After hitting the player, gravity is multiplied by this so the fish drops hard.
    [SerializeField] float dropGravityMultiplier = 3f;

    [Header("Dock")]
    [SerializeField] string dockTag = "Ground";

    FishData data;
    Transform sandbarCenter;
    Rigidbody2D rb;
    Collider2D body;
    State state;
    float stateTimer;
    int hp;
    int homeSide;               // water the fish jumped from: -1 = left, +1 = right

    // Called by the spawner instead of Awake/Start so the fish never runs without its data.
    public void Init(FishData d, Transform center)
    {
        data = d;
        sandbarCenter = center;
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();

        transform.localScale = Vector3.one * d.size;
        rb.mass = d.mass;
        hp = d.health;

        state = State.Waiting;
        rb.gravityScale = 0f;
        rb.velocity = Vector2.zero;
        stateTimer = Random.Range(data.idleTimeMin, data.idleTimeMax);
    }

    // ---------- State entry ----------

    void EnterFalling(Collider2D player)
    {
        state = State.Falling;
        // Kill the sideways motion and any bounce off the player, keeping only downward speed.
        rb.velocity = new Vector2(0f, Mathf.Min(rb.velocity.y, 0f));
        rb.gravityScale *= dropGravityMultiplier;

        // Without this, a fish that hit the player from above would land on their head
        // and sit there instead of falling to the dock. No need to undo it: the fish
        // never jumps again.
        Physics2D.IgnoreCollision(body, player, true);
    }

    void EnterSinking()
    {
        state = State.Sinking;
        rb.gravityScale = 0f;   // the water takes over; see FixedUpdate
        Destroy(gameObject, despawnDelay);
    }

    // ---------- Per-state behavior ----------

    void FixedUpdate()
    {
        if (data == null) return;

        switch (state)
        {
            case State.Waiting:
                rb.velocity = Vector2.zero;
                stateTimer -= Time.fixedDeltaTime;
                if (stateTimer <= 0f) Jump();
                break;

            case State.Sinking:
                // Ease from the landing speed toward a slow sink instead of snapping to it,
                // so the fish carries its momentum under before the water slows it.
                rb.velocity = Vector2.Lerp(rb.velocity, new Vector2(0f, -sinkSpeed),
                                           Mathf.Clamp01(waterDrag * Time.fixedDeltaTime));
                FaceVelocity();
                break;

            case State.Jumping:
            case State.Falling:
                FaceVelocity();
                break;
        }
    }

    void FaceVelocity()
    {
        Vector2 v = rb.velocity;
        if (v.sqrMagnitude > 0.01f)   // skip near zero, where the angle is meaningless and jitters
            rb.MoveRotation(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
    }

    // ---------- Jump ----------
    //   Cross:  leap over the dock into the water on the opposite side
    //   Attack: leap at the dock center (player's starting point)
    // Both solve for the launch velocity that lands exactly on the target, so the arcs
    // are aimed rather than random.

    void Jump()
    {
        state = State.Jumping;
        rb.gravityScale = data.baseGravity * data.size;
        float g = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;

        Vector2 start = transform.position;
        Vector2 center = sandbarCenter.position;
        homeSide = start.x < center.x ? -1 : 1;

        Vector2 target;
        if (Random.value < data.attackChance)
            target = center;
        else
            target = new Vector2(2f * center.x - start.x, start.y);   // mirror across the dock

        float apexY = Mathf.Max(start.y, target.y, center.y) + data.jumpApexHeight;

        // Pick the apex height first, then work backward:
        //   rise:      v_y = sqrt(2 g h_up)
        //   flight:    time up (v_y / g) + time to fall from apex to target (sqrt(2 h_down / g))
        //   sideways:  constant v_x covers the horizontal gap in exactly that flight time
        float vy = Mathf.Sqrt(2f * g * (apexY - start.y));
        float flightTime = vy / g + Mathf.Sqrt(2f * (apexY - target.y) / g);
        float vx = (target.x - start.x) / flightTime;

        rb.velocity = new Vector2(vx, vy);
    }

    // ---------- Water ----------

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Water")) return;

        // Only catch airborne fish on the way down; on the way up every fish crosses the
        // surface line while launching. A falling fish that misses the dock sinks too.
        bool airborne = state == State.Jumping || state == State.Falling;
        if (airborne && rb.velocity.y < 0f)
            EnterSinking();
    }

    // ---------- Contact ----------

    void OnCollisionEnter2D(Collision2D col)
    {
        // Checked in every state, so the dock kills a fish no matter how it got there.
        if (col.collider.CompareTag(dockTag))
        {
            Destroy(gameObject);
            return;
        }

        if (col.gameObject.CompareTag("Arrow"))
        {
            Destroy(gameObject);
        }
        
        // Only a jumping fish pushes, and switching to Falling right after means one push per jump.
        if (state != State.Jumping || !col.collider.CompareTag("Player")) return;

        PlayerMovementHandler player = col.collider.GetComponentInParent<PlayerMovementHandler>();
        if (player != null)
        {
            Vector2 dir = new Vector2(-homeSide, pushLift).normalized;
            player.ApplyKnockback(dir * data.pushForce);
        }

        if (col.rigidbody != null)
        {
            // Based on homeSide rather than current velocity: velocity can be near zero
            // or already deflected at contact, but homeSide always points at the far water.
            Vector2 dir = new Vector2(-homeSide, pushLift).normalized;
            col.rigidbody.AddForce(dir * data.pushForce, ForceMode2D.Impulse);
        }

        EnterFalling(col.collider);
    }

    // ---------- Getting shot ----------

    // Public entry point for whatever does the shooting (e.g. the arrow script).
    public void TakeHit(int damage)
    {
        hp -= damage;
        if (hp > 0) return;

        if (data.explosionPrefab != null)
        {
            Instantiate(data.explosionPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }
}