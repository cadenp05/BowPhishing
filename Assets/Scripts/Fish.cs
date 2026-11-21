using UnityEngine;

// A single fish, run as a two-state machine:
//   Idle     - bobs in the water with gravity off, waiting a random time before jumping
//   Jumping  - ballistic arc, either crossing to the other side or attacking the dock center
// Any fish that touches the dock dies and disappears.
//
// Setup:
//   Prefab:  Rigidbody2D (Dynamic), a NON-trigger Collider2D on the same object, this script.
//   Tags:    water trigger colliders = "Water", dock collider = dockTag (default "Ground"),
//            player = "Player".
//   Spawn points must not overlap the dock's collider, or fish die the moment they spawn.
[RequireComponent(typeof(Rigidbody2D))]
public class Fish : MonoBehaviour
{
    enum State { Idle, Jumping }

    [Header("Idle")]
    [SerializeField] float bobAmplitude = 0.15f;
    [SerializeField] float bobSpeed = 2f;

    [Header("Push")]
    // Upward part of the shove relative to sideways. A little lift breaks the player's
    // contact with the dock, so friction doesn't eat most of the push.
    [SerializeField] float pushLift = 0.3f;

    [Header("Dock")]
    [SerializeField] string dockTag = "Ground";

    FishData data;
    Transform sandbarCenter;
    Rigidbody2D rb;
    State state;
    float stateTimer;
    float bobPhase;
    int hp;
    int homeSide;          // water the fish jumped from: -1 = left, +1 = right
    bool hasPushed;

    // Called by the spawner instead of Awake/Start so the fish never runs without its data.
    public void Init(FishData d, Transform center)
    {
        data = d;
        sandbarCenter = center;
        rb = GetComponent<Rigidbody2D>();

        transform.localScale = Vector3.one * d.size;
        rb.mass = d.mass;
        hp = d.health;
        bobPhase = Random.value * Mathf.PI * 2f;   // random offset so fish don't bob in sync

        EnterIdle();
    }

    // ---------- State entry ----------

    void EnterIdle()
    {
        state = State.Idle;
        rb.gravityScale = 0f;   // off so the fish floats; the bob is driven directly in FixedUpdate
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.MoveRotation(0f);
        stateTimer = Random.Range(data.idleTimeMin, data.idleTimeMax);
    }

    // ---------- Per-state behavior ----------

    void FixedUpdate()
    {
        if (data == null) return;

        switch (state)
        {
            case State.Idle:
                // Setting velocity (the derivative of a sine bob, A*w*cos(w*t)) instead of
                // position keeps the Rigidbody in charge of movement, so collisions still work.
                float t = Time.time * bobSpeed + bobPhase;
                rb.velocity = new Vector2(0f, bobAmplitude * bobSpeed * Mathf.Cos(t));

                stateTimer -= Time.fixedDeltaTime;
                if (stateTimer <= 0f) Jump();
                break;

            case State.Jumping:
                Vector2 v = rb.velocity;
                if (v.sqrMagnitude > 0.01f)   // skip near zero, where the angle is meaningless and jitters
                    rb.MoveRotation(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                break;
        }
    }

    // ---------- Jump ----------
    //   Cross:  leap over the dock into the water on the opposite side
    //   Attack: leap at the dock center (player's starting point)
    // Both solve for the launch velocity that lands exactly on the target, so the arcs
    // are aimed rather than random.

    void Jump()
    {
        state = State.Jumping;
        hasPushed = false;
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
        // Only catch jumping fish on the way down; on the way up a fish can clip the
        // edge of a water collider while launching and would snap straight back to idle.
        if (other.CompareTag("Water") && state == State.Jumping && rb.velocity.y < 0f)
            EnterIdle();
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

        if (state != State.Jumping) return;   // idle fish never push

        if (col.collider.CompareTag("Player"))
        {
            // A fish can bounce and touch the player more than once per jump.
            if (hasPushed || col.rigidbody == null) return;
            hasPushed = true;

            // Based on homeSide rather than current velocity: velocity can be near zero
            // or already deflected at contact, but homeSide always points at the far water.
            Vector2 dir = new Vector2(-homeSide, pushLift).normalized;
            col.rigidbody.AddForce(dir * data.pushForce, ForceMode2D.Impulse);
        }
    }

    // ---------- Getting shot ----------

    // Public entry point for whatever does the shooting (e.g. the arrow script).
    public void TakeHit(int damage)
    {
        hp -= damage;
        if (hp > 0) return;

        if (data.explosionPrefab != null)
            Instantiate(data.explosionPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}