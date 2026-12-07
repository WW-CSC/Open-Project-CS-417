using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Spawns groups of mobs within a defined area up to a maximum active limit until stopped.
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

    [Header("Stop Behavior")]
    [Tooltip("If true, destroys any remaining spawned mobs when StopSpawning() is called.")]
    public bool destroyRemainingOnStop = false;

    private readonly List<GameObject> alive = new List<GameObject>();
    private Coroutine spawnRoutine;
    private bool isSpawning = false;

    public bool IsSpawning => isSpawning;

    private void OnEnable()
    {
        if (spawnOnStart)
        {
            StartSpawning();
        }
    }

    private void OnDisable()
    {
        StopSpawning();
    }

    public void StartSpawning()
    {
        if (isSpawning) return;

        isSpawning = true;
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (!isSpawning) return;

        isSpawning = false;

        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        if (destroyRemainingOnStop)
        {
            ClearAliveMobs();
        }
    }

    public void ClearAliveMobs()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] != null)
                Destroy(alive[i]);
        }
        alive.Clear();
    }

    private IEnumerator SpawnLoop()
    {
        if (spawnOnStart)
        {
            SpawnWave();
        }

        while (isSpawning)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            if (!isSpawning) yield break;
            SpawnWave();
        }
    }

    private void SpawnWave()
    {
        if (mobPrefabs == null || mobPrefabs.Length == 0) return;

        // Clean up references to mobs that have been killed/destroyed
        alive.RemoveAll(g => g == null);

        int batchCount = Random.Range(minBatchSize, maxBatchSize + 1);
        int areaIndex = NavMesh.GetAreaFromName(navMeshAreaName);
        int mask = areaIndex != -1 ? (1 << areaIndex) : NavMesh.AllAreas;

        for (int i = 0; i < batchCount; i++)
        {
            // Stop spawning if we hit the cap mid-wave
            if (alive.Count >= maxAlive) break;

            Vector3 pos = transform.position + new Vector3(
                Random.Range(-areaSize.x / 2f, areaSize.x / 2f),
                0f,
                Random.Range(-areaSize.z / 2f, areaSize.z / 2f));

            GameObject prefabToSpawn = mobPrefabs[Random.Range(0, mobPrefabs.Length)];
            Quaternion randomFacing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject spawnedMob = Instantiate(prefabToSpawn, pos, randomFacing);

            if (spawnedMob.TryGetComponent(out Mob mob))
                mob.target = playerTarget;

            if (spawnedMob.TryGetComponent(out NavMeshAgent agent))
                agent.areaMask = mask;

            alive.Add(spawnedMob);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, areaSize + Vector3.up * 0.1f);
    }
}