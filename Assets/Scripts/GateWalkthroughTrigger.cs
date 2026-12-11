using UnityEngine;

public class GateWalkthroughTrigger : MonoBehaviour
{
    public GateOpen gateScript;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            hasTriggered = true;
            foreach (Collider col in GetComponents<Collider>())
            {
                col.enabled = false;
            }

            Debug.Log($"[GateTrigger] Fired ONCE by {other.name} on frame {Time.frameCount}");

            gateScript.StartLevelAndLock();
            gameObject.SetActive(false);
        }
    }

    public bool isTriggered()
    {
        return hasTriggered;
    }
}