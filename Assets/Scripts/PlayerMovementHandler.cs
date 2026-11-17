using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovementHandler : MonoBehaviour
{

    [Header("Movement")]

    [SerializeField] private float horizontal = 0f;
    [SerializeField] private float speed = 8f;


    [SerializeField] private float jumpingPower = 16f;
    [SerializeField, Range(0f, 1f)] private float jumpingReleaseDampening = 0.5f;
    [SerializeField] private float jumpBufferTime = 0.15f; // Buffer period (seconds)
    private float jumpBufferCounter;    

    [SerializeField] private float hangTime;
    private float hangTimeCounter;

    [SerializeField] private float coyoteTime = 0.1f; // How long you can jump after leaving the ground (for falling off of ledges)
    private float coyoteTimeCounter;

    // [SerializeField] private int midairJumps = 0; // may not be used if we decide on having only one jump

    //private bool isFacingRight = true;


    [Header("Collisions")]

    [SerializeField] private Rigidbody2D rb;

    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCollisionRadius = 0.5f;


    void Update()
    {
        horizontal = Input.GetAxisRaw("Horizontal");

        // Decrement counters (jump buffer, coyote time, etc.) if they're active
        DecrementCounters();
        

        // Give the player a small grace period so jumps don't have to be frame perfect
        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferTime;
        }

        // If the player recently pressed the jump button and they're grounded or were grounded a moment ago, let them jump
        if (jumpBufferCounter > 0 && CanJump())
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpingPower);
            jumpBufferCounter = 0; // prevent the player from accidentally jumping multiple times
        }

        // Allow the player to jump lower or higher depending on when they release the jump button
        if (Input.GetButtonUp("Jump") && rb.velocity.y > 0f)
        {
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * (1 - jumpingReleaseDampening));
        }

        // Check if the player is facing the wrong direction relative to their movement direction, 
        // and flip their sprite if so
        //Flip();
    }

    private void FixedUpdate()
    {
        rb.velocity = new Vector2(horizontal * speed, rb.velocity.y);
    }

    // The player can jump either if they're grounded or have time left for coyote time
    private bool CanJump()
    {
        // If the player is on the ground
        if (Physics2D.OverlapCircle(groundCheck.position, groundCollisionRadius, groundLayer))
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

    //private void Flip()
    //{
        // If the player is facing right and moving left, make them face left, and vice versa
     //   if (isFacingRight && horizontal < 0f || !isFacingRight && horizontal > 0) {
     //       isFacingRight = !isFacingRight;
    //        Vector3 localScale = transform.localScale;
    //        localScale.x *= -1;
    //        transform.localScale = localScale;
    //    }
  //  }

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
