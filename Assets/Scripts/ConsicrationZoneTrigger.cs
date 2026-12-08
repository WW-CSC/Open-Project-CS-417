using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ConsicrationZoneTrigger : MonoBehaviour
{
    [SerializeField] private string mobTag = "Mob";
    [SerializeField] private string playerTag = "Player";
    private ConsicrationObject wellController;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        wellController = GetComponentInParent<ConsicrationObject>();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(IsTagged(other, playerTag));
        if (IsTagged(other, mobTag))
            wellController.RegisterMob(other);
        else if (IsTagged(other, playerTag))
            wellController.RegisterPlayer(other);
        Debug.Log(wellController.IsPlayerInZone);
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsTagged(other, mobTag))
            wellController.UnregisterMob(other);
        else if (IsTagged(other, playerTag))
            wellController.UnregisterPlayer(other);
    }
    private bool IsTagged(Collider other, string targetTag)
    {
        return other.CompareTag(targetTag) ||other.transform.root.CompareTag(targetTag) || (other.transform.parent != null && other.transform.parent.CompareTag(targetTag));
    }
}