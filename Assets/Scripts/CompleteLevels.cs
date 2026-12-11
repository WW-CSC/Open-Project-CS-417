using System.Collections.Generic;
using UnityEngine;

public class CompleteLevels : MonoBehaviour
{
    public static CompleteLevels Instance { get; private set; }

    [Header("Required Completion IDs")]
    public string level1Id = "Level1";
    public string level2Id = "Level2";

    [Header("Spawn & Glow Targets")]
    [Tooltip("The prefab to spawn once both levels are complete.")]
    public GameObject prefabToSpawn;

    [Tooltip("Exact position and rotation where the prefab will spawn.")]
    public Transform spawnPoint;

    [Tooltip("A second object already in the scene that should also glow.")]
    public Lureglow otherObjectToGlow;

    // Static so it remembers completed levels even across scene loads
    private static readonly HashSet<string> CompletedIds = new HashSet<string>();
    private bool _rewardTriggered = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // In case both levels finished in earlier scenes before entering this scene
        CheckAndTriggerReward();
    }

    public static void MarkComplete(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        CompletedIds.Add(id);

        if (Instance != null)
        {
            Instance.CheckAndTriggerReward();
        }
    }

    private void CheckAndTriggerReward()
    {
        if (_rewardTriggered) return;

        if (CompletedIds.Contains(level1Id) && CompletedIds.Contains(level2Id))
        {
            _rewardTriggered = true;

            // 1. Spawn the prefab at the spawn point and make it glow
            if (prefabToSpawn != null && spawnPoint != null)
            {
                GameObject spawned = Instantiate(prefabToSpawn, spawnPoint.position, spawnPoint.rotation);

                if (spawned.TryGetComponent<Lureglow>(out var spawnedGlow))
                {
                    spawnedGlow.StartLureGlow();
                }
            }

            // 2. Make the other object glow
            if (otherObjectToGlow != null)
            {
                otherObjectToGlow.StartLureGlow();
            }
        }
    }
}