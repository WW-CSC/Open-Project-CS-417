using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Graveyard : MonoBehaviour
{
    public string completionId = "Level2";
    public GateWalkthroughTrigger trigger;
    public GateOpen gate;
    public GameObject miniBossPrefab;
    public Transform bossSpawnPoint;                     // Optional: exact spot where the boss spawns
    private GameObject activeMiniBoss;
    public GameObject[] mobPrefabs;                      // Drag one or more mob prefabs here
    public Vector3 areaSize = new Vector3(10f, 0f, 10f); // Ground area where mobs will spawn
    public string navMeshAreaName = "Graveyard";
    public Transform playerTarget;

    [Header("Spawn Timing & Limits")]
    public float minInterval = 15f;
    public float maxInterval = 30f;
    public int minBatchSize = 2;                         // Minimum mobs to spawn per wave
    public int maxBatchSize = 4;                         // Maximum mobs to spawn per wave
    public int maxAlive = 10;                            // Total mobs allowed alive at once
    private bool levelStarted = false;
    private bool levelCompleted = false;
    readonly List<GameObject> alive = new List<GameObject>();

    IEnumerator Start()
    {

        yield return new WaitUntil(() => levelStarted);
        SpawnMiniBoss();
        SpawnWave();
        while (activeMiniBoss != null)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            if (activeMiniBoss != null)
            {
                SpawnWave();
            }
        }
        levelCompleted = true;

    }

    void Update()
    {
        if (trigger.isTriggered() != false && levelStarted != true)
        {
            levelStarted = true;
        }
        if(levelCompleted != false)
        {
            gate.CompleteLevelAndUnlock();
            CompleteLevels.MarkComplete(completionId);
        }
    }

    void SpawnMiniBoss()
    {
        if (miniBossPrefab == null) return;

        Vector3 spawnPos = bossSpawnPoint != null ? bossSpawnPoint.position : transform.position;
        Quaternion spawnRot = bossSpawnPoint != null ? bossSpawnPoint.rotation : transform.rotation;

        activeMiniBoss = Instantiate(miniBossPrefab, spawnPos, spawnRot);
        int areaIndex = NavMesh.GetAreaFromName(navMeshAreaName);
        int mask = areaIndex != -1 ? (1 << areaIndex) : NavMesh.AllAreas;

        if (activeMiniBoss.TryGetComponent<Mob>(out Mob bossMob))
        {
            bossMob.target = playerTarget;
        }

        if (activeMiniBoss.TryGetComponent<NavMeshAgent>(out NavMeshAgent agent))
        {
            agent.areaMask = mask;
        }
    }

    void SpawnWave()
    {
        if (mobPrefabs == null || mobPrefabs.Length == 0) return;

        alive.RemoveAll(g => g == null);

        int batchCount = Random.Range(minBatchSize, maxBatchSize + 1);
        int areaIndex = UnityEngine.AI.NavMesh.GetAreaFromName(navMeshAreaName);
        int mask = areaIndex != -1 ? (1 << areaIndex) : UnityEngine.AI.NavMesh.AllAreas;
        for (int i = 0; i < batchCount; i++)
        {
            if (alive.Count >= maxAlive) break;

            var pos = transform.position + new Vector3(
                Random.Range(-areaSize.x / 2f, areaSize.x / 2f),
                0f,
                Random.Range(-areaSize.z / 2f, areaSize.z / 2f));

            Vector3 spawnPos = pos;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, mask))
            {
                spawnPos = hit.position;
            }

            GameObject prefabToSpawn = mobPrefabs[Random.Range(0, mobPrefabs.Length)];
            GameObject spawnedMob = Instantiate(prefabToSpawn, spawnPos, transform.rotation);

            if (spawnedMob.TryGetComponent<Mob>(out Mob mob))
            {
                mob.target = playerTarget;
            }

            if (spawnedMob.TryGetComponent<NavMeshAgent>(out NavMeshAgent agent))
            {
                // 2. Disable before changing areaMask so Unity resets its NavMesh attachment
                agent.enabled = false;
                agent.areaMask = mask;
                agent.enabled = true;

                // 3. Snap the agent cleanly onto the Graveyard NavMesh
                agent.Warp(spawnPos);
            }

            alive.Add(spawnedMob);

        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, areaSize + Vector3.up * 0.1f);
    }
}
