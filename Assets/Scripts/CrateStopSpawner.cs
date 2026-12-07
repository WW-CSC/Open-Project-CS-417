using UnityEngine;

public class CrateStopSpawner : MonoBehaviour
{
    public string completionId = "Level1";
    public MobAreaSpawner spawnerToStop;
    [Tooltip("Optional: Any extra pre-placed mobs in the scene to kill when the crate opens.")]
    public Mob[] extraMobsToKill;

    [Header("Optional Trigger Activation")]
    public bool openOnPlayerTrigger = false;

    private bool isOpened = false;

    // Call this from your crate opening / interaction script
    public void OpenCrate()
    {
        if (isOpened) return;
        isOpened = true;

        if (spawnerToStop != null)
        {
            spawnerToStop.StopSpawning();
            spawnerToStop.ClearAliveMobs();
        }

        if (extraMobsToKill != null)
        {
            foreach (Mob mob in extraMobsToKill)
            {
                if (mob != null)
                {
                    Destroy(mob.gameObject);
                }
            }
        }
        CompleteLevels.MarkComplete(completionId);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!openOnPlayerTrigger || isOpened) return;

        if (other.CompareTag("Player"))
        {
            OpenCrate();
        }
    }
}