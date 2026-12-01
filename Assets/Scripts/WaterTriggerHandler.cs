using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaterTriggerHandler : MonoBehaviour
{
    [Header("Collisions")]
    [SerializeField] private LayerMask waterMask;

    [Header("Audio")]
    [SerializeField] private AudioClip enterWaterSound;
    [SerializeField, Range(0f, 1f)] private float enterWaterVolume = 0.5f;
    private float nextEnterSoundTime;
    [SerializeField] private AudioClip exitWaterSound;
    [SerializeField, Range(0f, 1f)] private float exitWaterVolume = 0.5f;
    private float nextExitSoundTime;

    private EdgeCollider2D edgeCollider;

    private Water water;

    private void Awake()
    {
        edgeCollider = GetComponent<EdgeCollider2D>();
        water = GetComponent<Water>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Check if the collision is within the waterMask
        if ((waterMask.value & (1 << collision.gameObject.layer)) > 0)
        {
            Rigidbody2D rb = collision.GetComponentInParent<Rigidbody2D>();

            if (rb)
            {
                // Get where the collision happened
                Vector2 localPos = gameObject.transform.localPosition;
                Vector2 hitObjectPos = collision.transform.position;
                Bounds hitObjectBounds = collision.bounds;

                Vector3 spawnPos = Vector3.zero;
                
                if (collision.transform.position.y >= edgeCollider.points[1].y + edgeCollider.offset.y + localPos.y)
                {
                    // Water was hit from above
                    spawnPos = hitObjectPos - new Vector2(0f, hitObjectBounds.extents.y);

                    if (enterWaterSound != null && Time.time >= nextEnterSoundTime)
                    {
                        AudioManager.instance.PlaySound(enterWaterSound, collision.transform, enterWaterVolume);
                        nextEnterSoundTime = Time.time + enterWaterSound.length;
                    }
                }
                else
                {
                    // Water was hit from below
                    spawnPos = hitObjectPos + new Vector2(0f, hitObjectBounds.extents.y); 

                    if (exitWaterSound != null && Time.time >= nextExitSoundTime)
                    {
                        AudioManager.instance.PlaySound(exitWaterSound, collision.transform, exitWaterVolume);
                        nextExitSoundTime = Time.time + exitWaterSound.length;
                    }                }

                int multiplier = 1;
                if (rb.velocity.y < 0)
                {
                    multiplier = -1;
                }
                
                // Cap the splash point to a max velocity
                float vel = rb.velocity.y * water.forceMultiplier;
                vel = Mathf.Clamp(Mathf.Abs(vel), 0f, water.maxForce);
                vel *= multiplier;

                water.Splash(collision, vel);
            }
        }
    }
}
