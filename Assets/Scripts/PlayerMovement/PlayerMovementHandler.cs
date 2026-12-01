using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMovementHandler : MonoBehaviour
{

    [Header("Movement")]

    [SerializeField] public float maxSpeed = 8f;
    [SerializeField] public float groundAcceleration = 120f;
    [SerializeField] public float groundDeceleration = 160f;
    [SerializeField] public float airAcceleration = 35f;
    [SerializeField] public float airDeceleration = 20f;
    [SerializeField] private float horizontalDir = 0f; // -1 for left, +1 for right, 0 if not moving


    [Header("Jumping")]

    [SerializeField] private float jumpingPower = 16f;
    [SerializeField, Range(0f, 1f)] private float jumpingReleaseDampening = 0.5f;
    [SerializeField] private float jumpBufferTime = 0.15f; // Buffer period (seconds)
    private float jumpBufferCounter;    

    // [SerializeField] private float hangTime;
    // private float hangTimeCounter;

    [SerializeField] private float coyoteTime = 0.1f; // How long you can jump after leaving the ground (for falling off of ledges)
    private float coyoteTimeCounter;

    // [SerializeField] private int midairJumps = 0; // may not be used if we decide on having only one jump

    private bool isFacingRight = true;
    private bool isMoving;

    [Header("Collisions")]

    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCollisionRadius = 0.5f;
    [SerializeField] private LayerMask groundLayer;


    [Header("Animation and visuals")]
    [SerializeField] private Transform bodyVisuals;
    [SerializeField] public Animator anim;
    public StateMachine stateMachine;

    [Header("Audio")]
    [SerializeField] private AudioClip hitSound;

    private void Awake()
    {
        stateMachine = new StateMachine();
    }

    private void Start()
    {
        // Start the player in IdleState
        stateMachine.Initialize(new IdleState(this));
    }

    void Update()
    {
        // Decrement counters (jump buffer, coyote time, etc.) if they're active
        DecrementCounters();

        horizontalDir = Input.GetAxisRaw("Horizontal");

        isMoving = Mathf.Abs(horizontalDir) > 0.1f;

        // Give the player a small grace period for jumps so they don't have to be frame perfect
        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferTime;
        }

        // Allow the player to jump lower or higher depending on when they release the jump button
        if (Input.GetButtonUp("Jump") && rb.velocity.y > 0f)
        {
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * (1 - jumpingReleaseDampening));
        }

        stateMachine.Update();

        // If the player has fallen off of the dock, end the game
        if (groundCheck.transform.position.y <= -9f)
        {
            SceneManager.LoadScene("OverScreen");
        }
    }

    void FixedUpdate()
    {
        stateMachine.FixedUpdate();
    }

    public bool IsGrounded() {
        return (Physics2D.OverlapCircle(groundCheck.position, groundCollisionRadius, groundLayer));
    }

    public bool IsMoving()
    {
        return isMoving;
    }

    public void MovePlayer()
    {
        // Calculate the speed the player wants to reach
        float targetSpeed = horizontalDir * maxSpeed;

        bool isAccelerating = Mathf.Abs(targetSpeed) > 0.01f;
        float accelRate;

        if (IsGrounded())
        {
            if (isAccelerating) {
                accelRate = groundAcceleration;
            }
            else
            {
                accelRate = groundDeceleration;
            }
        }
        else
        {
            if (isAccelerating) {
                accelRate = airAcceleration;
            }
            else
            {
                accelRate = airDeceleration;
            }
        }

        // Move current x velocity toward targetSpeed
        float newX = Mathf.MoveTowards(rb.velocity.x, targetSpeed, accelRate * Time.fixedDeltaTime);

        rb.velocity = new Vector2(newX, rb.velocity.y);


        // Jumping

        // If the player recently pressed the jump button and they're grounded or were grounded a moment ago, let them jump
        if (jumpBufferCounter > 0 && CanJump())
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpingPower);
            jumpBufferCounter = 0; // prevent the player from accidentally jumping multiple times
        }

        // Check if the player is facing the wrong direction relative to their movement direction, 
        // and flip their sprite if so
        Flip();
    }

    // The player can jump either if they're grounded or have time left for coyote time
    private bool CanJump()
    {
        if (IsGrounded())
        {
            // Keep coyote time at its max value so long as the player is on the ground
            if (coyoteTimeCounter < coyoteTime)
            {
                coyoteTimeCounter = coyoteTime;
            }
            return true;
        }
        else
        {
            return false;
        }
    }

    public void ApplyKnockback(Vector2 knockbackForce)
    {
        rb.AddForce(knockbackForce, ForceMode2D.Impulse);
        AudioManager.instance.PlaySound(hitSound, groundCheck.gameObject.transform, 0.65f, true);
    }

    private void DecrementCounters()
    {
        if (jumpBufferCounter > 0)
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        if (coyoteTimeCounter > 0)
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
    }

    private void Flip()
    {
        // If the player is facing right and moving left, make the sprite face left, and vice versa
        if (isFacingRight && horizontalDir < 0f || !isFacingRight && horizontalDir > 0f) {
            isFacingRight = !isFacingRight;
            Vector3 visualScale = bodyVisuals.localScale;
            visualScale.x *= -1f;
            bodyVisuals.localScale = visualScale;
        }
    }

    // Draw ground collision radius for debugging
    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCollisionRadius);
        }
    }
}
