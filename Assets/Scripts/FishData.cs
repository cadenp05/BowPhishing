using UnityEngine;

// Tuning data for one fish type (small / medium / large).
// A ScriptableObject so each size is its own asset tuned in the Inspector,
// and balancing never requires touching the spawner or fish code.
// Create via: Project window > right-click > Create > Fish > Fish Data
[CreateAssetMenu(fileName = "FishData", menuName = "Fish/Fish Data")]
public class FishData : ScriptableObject
{
    [Header("Identity")]
    public string fishName;
    public GameObject prefab;              // needs Fish, Rigidbody2D, and a non-trigger Collider2D
    public GameObject explosionPrefab;

    [Header("Scoring")]
    // Point value for the type of fish
    public int pointValue = 200;

    [Header("Spawning")]
    // Relative weight, not a percentage: 6/3/1 gives 60/30/10%. A fourth fish
    // can be added later without rebalancing the others to sum to 100.
    public float spawnWeight = 1f;

    [Header("Size & Physics")]
    public float size = 1f;
    // Multiplied by size in Fish.Jump(), so bigger fish fall faster along the same arc shape.
    public float baseGravity = 1f;

    [Header("Weight & Force")]
    // Kept separate from pushForce on purpose: mass is how hard the fish physically
    // collides (and how little it bounces off), pushForce is the deliberate shove
    // meant to knock the player into the water.
    public float mass = 1f;
    // Applied as an impulse, so the player's speed change is pushForce / player mass.
    public float pushForce = 8f;

    [Header("Behavior")]
    // How long a freshly spawned fish waits underwater (hidden) before its one jump.
    public float idleTimeMin = 1f;
    public float idleTimeMax = 3f;
    // Measured above the sandbar center (not the fish) so cross jumps always clear the sand.
    public float jumpApexHeight = 4f;
    [Range(0f, 1f)]
    public float attackChance = 0.5f;      // otherwise the fish crosses to the other side
    public int health = 1;
}