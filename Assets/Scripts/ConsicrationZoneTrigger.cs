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
        if (other.CompareTag(mobTag))
            wellController.RegisterMob(other);
        else if (other.CompareTag(playerTag))
            wellController.RegisterPlayer(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(mobTag))
            wellController.UnregisterMob(other);
        else if (other.CompareTag(playerTag))
            wellController.UnregisterPlayer(other);
    }
}