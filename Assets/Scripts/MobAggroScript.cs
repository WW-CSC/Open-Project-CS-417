using UnityEngine;

public class MobAggroScript : MonoBehaviour
{
    [Tooltip("Mobs that will switch from patrolling to chasing the player.")]
    public Mob[] mobsToAlert;
    public bool triggerOnce = true;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("eventCollision");
        if (hasTriggered && triggerOnce) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            foreach (Mob mob in mobsToAlert)
            {
                if (mob != null)
                {
                    mob.SetTarget(other.transform);
                }
            }
        }
    }
}