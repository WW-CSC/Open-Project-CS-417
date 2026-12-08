using UnityEngine;

public class BossKillStopSpawner : MonoBehaviour
{
    public MobAreaSpawner spawnerToStop;
    [Tooltip("Also destroy any remaining mobs spawned by this spawner when the boss dies.")]
    public bool clearRemainingMobs = true;

    private void OnDestroy()
    {
        // Prevent errors when stopping Play Mode or unloading the scene
        if (!gameObject.scene.isLoaded) return;

        if (spawnerToStop != null)
        {
            spawnerToStop.StopSpawning();

            if (clearRemainingMobs)
            {
                spawnerToStop.ClearAliveMobs();
            }
        }
    }
}