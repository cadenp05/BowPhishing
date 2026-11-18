using UnityEngine;

// Decorative fish that bobs and drifts in place forever. It never jumps, has no physics,
// and nothing can hit it. Place it directly in the scene; it doesn't use the spawner.
//
// Setup: a fish sprite with this script. No Rigidbody2D or collider.
//        Draw it IN FRONT of the water (higher Order in Layer than the water sprite)
//        so it's visible, unlike the hidden jumping fish.
[RequireComponent(typeof(SpriteRenderer))]
public class AmbientFish : MonoBehaviour
{
    [SerializeField] float bobAmplitude = 0.1f;
    [SerializeField] float bobSpeed = 2f;
    // How far it drifts left and right of where you placed it. 0 = bob in place only.
    [SerializeField] float driftDistance = 0.75f;
    [SerializeField] float driftSpeed = 0.4f;

    SpriteRenderer sprite;
    Vector3 home;
    float phase;

    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
        home = transform.position;
        phase = Random.value * 100f;   // so several ambient fish don't move in sync
    }

    // Moved by Transform rather than physics: it's pure decoration, so there's nothing
    // for a Rigidbody to do.
    void Update()
    {
        float t = Time.time + phase;
        float x = Mathf.Sin(t * driftSpeed) * driftDistance;
        float y = Mathf.Sin(t * bobSpeed) * bobAmplitude;
        transform.position = home + new Vector3(x, y, 0f);

        // Face the way it's drifting. cos is the direction of the sine drift's motion;
        // the art faces right, so flip it while moving left.
        if (driftDistance > 0f)
            sprite.flipX = Mathf.Cos(t * driftSpeed) < 0f;
    }
}
