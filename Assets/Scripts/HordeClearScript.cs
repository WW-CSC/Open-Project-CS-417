using UnityEngine;
using UnityEngine.AI;

public class HordeClearTrigger : MonoBehaviour
{
    [Tooltip("Parent object holding the pre-placed horde mobs as children.")]
    public Transform hordeParent;
    public MobAreaSpawner spawnerToStart;

    [Header("Wolf Boss Spawn Settings")]
    public GameObject wolfBossPrefab;
    [Tooltip("Optional exact spawn location. If empty, spawns randomly inside spawnerToStart's area.")]
    public Transform bossSpawnPoint;
    public Transform playerTarget;
    public string navMeshAreaName = "Fields";
    public bool clearRemainingOnBossDeath = true;

    public bool triggerOnce = true;
    private bool hasTriggered = false;

    private void Start()
    {
        if (hordeParent == null)
        {
            hordeParent = transform;
        }
    }

    private void Update()
    {
        if (hasTriggered && triggerOnce) return;

        // Destroy() finishes at the end of the frame, so childCount reaches 0 once all mobs die
        if (hordeParent != null && hordeParent.childCount == 0)
        {
            hasTriggered = true;

            if (spawnerToStart != null)
            {
                spawnerToStart.StartSpawning();
            }

            if (wolfBossPrefab != null)
            {
                SpawnWolfBoss();
            }
        }
    }
    private void SpawnWolfBoss()
    {
        int areaIndex = NavMesh.GetAreaFromName(navMeshAreaName);
        int mask = areaIndex != -1 ? (1 << areaIndex) : NavMesh.AllAreas;

        Vector3 desiredPos = bossSpawnPoint != null
            ? bossSpawnPoint.position
            : (spawnerToStart != null
                ? spawnerToStart.transform.position + new Vector3(
                    Random.Range(-spawnerToStart.areaSize.x / 2f, spawnerToStart.areaSize.x / 2f),
                    0f,
                    Random.Range(-spawnerToStart.areaSize.z / 2f, spawnerToStart.areaSize.z / 2f))
                : transform.position);

        // Match the prefab's exact Agent Type (e.g., Humanoid vs Wolf) during SamplePosition
        int agentTypeID = wolfBossPrefab.TryGetComponent(out NavMeshAgent prefabAgent)
            ? prefabAgent.agentTypeID
            : 0;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = agentTypeID,
            areaMask = mask
        };

        if (!NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 25f, filter))
        {
            Debug.LogError($"WolfBoss could not find a baked NavMesh for AgentTypeID {agentTypeID} and Area '{navMeshAreaName}' within 25 units of {desiredPos}!", this);
            return;
        }

        Quaternion spawnRot = bossSpawnPoint != null
            ? bossSpawnPoint.rotation
            : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject spawnedBoss = Instantiate(wolfBossPrefab, hit.position, spawnRot);

        if (spawnedBoss.TryGetComponent(out NavMeshAgent agent))
        {
            agent.areaMask = mask;
            agent.Warp(hit.position);
        }

        if (spawnedBoss.TryGetComponent(out Mob mob))
        {
            mob.SetTarget(playerTarget != null ? playerTarget : (spawnerToStart != null ? spawnerToStart.playerTarget : null));
        }

        if (!spawnedBoss.TryGetComponent(out BossKillStopSpawner stopHandler))
        {
            stopHandler = spawnedBoss.AddComponent<BossKillStopSpawner>();
        }
        stopHandler.spawnerToStop = spawnerToStart;
        stopHandler.clearRemainingMobs = clearRemainingOnBossDeath;
    }
}