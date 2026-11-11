using UnityEngine;

// A single fish, run as a three-state machine:
//   Idle     - bobs in the water with gravity off, waiting a random time before jumping
//   Jumping  - ballistic arc, either crossing to the other side or attacking the sandbar center
//   Flopping - landed on the sandbar; hops back toward the water it came from
//
// Setup:
//   Prefab:  Rigidbody2D (Dynamic), a NON-trigger Collider2D on the same object, this script.
//   Tags:    water trigger colliders = "Water", sandbar collider = "Ground", player = "Player".
//   Layers:  create "FishFlopping", then in Project Settings > Physics 2D > Layer Collision
//            Matrix, untick FishFlopping x Player.
[RequireComponent(typeof(Rigidbody2D))]
public class Fish : MonoBehaviour
{
    enum State { Idle, Jumping, Flopping }

    [Header("Idle")]
    [SerializeField] float bobAmplitude = 0.15f;
    [SerializeField] float bobSpeed = 2f;

    [Header("Push")]
    // Upward part of the shove relative to sideways. A little lift breaks the player's
    // contact with the sand, so friction doesn't eat most of the push.
    [SerializeField] float pushLift = 0.3f;

    [Header("Flopping")]
    [SerializeField] string floppingLayerName = "FishFlopping";
    [SerializeField] float flopInterval = 0.4f;
    [SerializeField] float flopSideSpeed = 2f;
    [SerializeField] float flopUpSpeed = 3f;

    FishData data;
    Transform sandbarCenter;
    Rigidbody2D rb;
    State state;
    float stateTimer;
    float bobPhase;
    int hp;
    int homeSide;          // water the fish jumped from: -1 = left, +1 = right
    bool hasPushed;
    int normalLayer;
    int floppingLayer;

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

        normalLayer = gameObject.layer;
        floppingLayer = LayerMask.NameToLayer(floppingLayerName);
        if (floppingLayer == -1)
            Debug.LogWarning($"Layer '{floppingLayerName}' doesn't exist. Flopping fish will still hit the player.");

        EnterIdle();
    }

    // ---------- State entry ----------

    void EnterIdle()
    {
        state = State.Idle;
        gameObject.layer = normalLayer;
        rb.gravityScale = 0f;   // off so the fish floats; the bob is driven directly in FixedUpdate
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.MoveRotation(0f);
        stateTimer = Random.Range(data.idleTimeMin, data.idleTimeMax);
    }

    void EnterFlop()
    {
        state = State.Flopping;
        // Swapping layers lets the collision matrix ignore the player entirely, so a
        // flopping fish can't block, push, or get stood on. Simpler and more reliable
        // than filtering collisions in code.
        if (floppingLayer != -1) gameObject.layer = floppingLayer;
        rb.angularVelocity = 0f;
        rb.MoveRotation(0f);
        stateTimer = flopInterval;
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

            case State.Flopping:
                rb.MoveRotation(0f);
                stateTimer -= Time.fixedDeltaTime;
                if (stateTimer <= 0f)
                {
                    // Velocity, not force, so every fish size hops the same regardless of mass.
                    rb.velocity = new Vector2(homeSide * flopSideSpeed, flopUpSpeed);
                    stateTimer = flopInterval;
                }
                break;
        }
    }

    // ---------- Jump ----------
    //   Cross:  leap over the sandbar into the water on the opposite side
    //   Attack: leap at the sandbar center (player's starting point)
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
            target = new Vector2(2f * center.x - start.x, start.y);   // mirror across the sandbar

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

        // Only catch jumping fish on the way down; on the way up a fish can clip the
        // edge of a water collider while launching and would snap straight back to idle.
        bool fallingIn = state == State.Jumping && rb.velocity.y < 0f;
        if (fallingIn || state == State.Flopping)
            EnterIdle();
    }

    // ---------- Contact ----------

    void OnCollisionEnter2D(Collision2D col)
    {
        // The layer swap already stops flopping fish from touching the player; this guard
        // also covers idle fish and anything that overlaps during a state change.
        if (state != State.Jumping) return;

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
        else if (col.collider.CompareTag("Ground"))
        {
            EnterFlop();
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