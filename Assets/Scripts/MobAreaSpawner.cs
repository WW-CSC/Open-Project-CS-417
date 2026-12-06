using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Spawns groups of mobs within a defined area up to a maximum active limit.
public class MobAreaSpawner : MonoBehaviour
{
    [Header("Mob Settings")]
    public GameObject[] mobPrefabs;                      // Drag one or more mob prefabs here
    public Vector3 areaSize = new Vector3(10f, 0f, 10f); // Ground area where mobs will spawn
    public string navMeshAreaName = "Village";

    public Transform playerTarget;

    [Header("Spawn Timing & Limits")]
    public float minInterval = 15f;
    public float maxInterval = 45f;
    public int minBatchSize = 2;                         // Minimum mobs to spawn per wave
    public int maxBatchSize = 4;                         // Maximum mobs to spawn per wave
    public int maxAlive = 10;                            // Total mobs allowed alive at once
    public bool spawnOnStart = true;                     // Spawn an initial wave immediately

    readonly List<GameObject> alive = new List<GameObject>();

    IEnumerator Start()
    {

	if (spawnOnStart)
        {
            SpawnWave();
        }

        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            SpawnWave();
        }
    }

    void SpawnWave()
    {
        if (mobPrefabs == null || mobPrefabs.Length == 0) return;

        // Clean up references to mobs that have been killed/destroyed
        alive.RemoveAll(g => g == null);

        int batchCount = Random.Range(minBatchSize, maxBatchSize + 1);
	int areaIndex = UnityEngine.AI.NavMesh.GetAreaFromName(navMeshAreaName);
	int mask = areaIndex != -1 ? (1 << areaIndex) : UnityEngine.AI.NavMesh.AllAreas;
        for (int i = 0; i < batchCount; i++)
        {
            // Stop spawning if we hit the cap mid-wave
            if (alive.Count >= maxAlive) break;

            var pos = transform.position + new Vector3(
                Random.Range(-areaSize.x / 2f, areaSize.x / 2f),
                0f,
                Random.Range(-areaSize.z / 2f, areaSize.z / 2f));

            // Pick a random mob prefab and give it a random Y-axis facing direction
            GameObject prefabToSpawn = mobPrefabs[Random.Range(0, mobPrefabs.Length)];
            Quaternion randomFacing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject spawnedMob = Instantiate(prefabToSpawn, pos, randomFacing);
            spawnedMob.GetComponent<Mob>().target = playerTarget;
	    UnityEngine.AI.NavMeshAgent agent = spawnedMob.GetComponent<UnityEngine.AI.NavMeshAgent>();
	    agent.areaMask = mask;
            alive.Add(spawnedMob);

    }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, areaSize + Vector3.up * 0.1f);
    }
}