using System.Collections.Generic;
using UnityEngine;

// Spawns waves of fish at random intervals, choosing each fish's type by weighted chance.
// Spawn points are empty GameObjects placed underwater on both sides of the sandbar.
public class FishSpawner : MonoBehaviour
{
    [SerializeField] FishData[] fishTypes;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] Transform sandbarCenter;   // player's starting point; the attack-jump target

    [Header("Timing")]
    [SerializeField] float minInterval = 2f;
    [SerializeField] float maxInterval = 5f;

    [Header("Counts")]
    [SerializeField] int minPerWave = 1;
    [SerializeField] int maxPerWave = 3;
    // Waves can arrive faster than fish get shot, so without a cap the water slowly fills up.
    [SerializeField] int maxAlive = 6;

    readonly List<Fish> alive = new List<Fish>();
    float timer;

    void Start() => timer = Random.Range(minInterval, maxInterval);

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        // Destroyed objects compare equal to null in Unity, so this drops fish that were shot.
        alive.RemoveAll(f => f == null);

        // Random.Range's int overload excludes the max, hence the +1.
        int count = Random.Range(minPerWave, maxPerWave + 1);
        for (int i = 0; i < count && alive.Count < maxAlive; i++)
            Spawn(PickWeighted());

        timer = Random.Range(minInterval, maxInterval);
    }

    // Roll a point along the combined weight, then walk the list until the roll lands
    // inside a fish's slice. Bigger weight = bigger slice = more likely to be picked.
    FishData PickWeighted()
    {
        float total = 0f;
        foreach (var f in fishTypes) total += f.spawnWeight;

        float roll = Random.value * total;
        foreach (var f in fishTypes)
        {
            roll -= f.spawnWeight;
            if (roll <= 0f) return f;
        }
        return fishTypes[fishTypes.Length - 1];   // only reachable through float rounding at the top of the range
    }

    void Spawn(FishData data)
    {
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        GameObject go = Instantiate(data.prefab, point.position, Quaternion.identity);

        Fish fish = go.GetComponent<Fish>();
        fish.Init(data, sandbarCenter);
        alive.Add(fish);
    }
}