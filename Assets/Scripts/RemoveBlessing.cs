using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RemoveBlessing : MonoBehaviour
{
    public string requiredTag = "";

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            return;
        Weapon weapon = other.GetComponent<Weapon>();
        if (weapon != null)
        {
            weapon.Unbless();
        }
        Blessed glowController = other.GetComponentInParent<Blessed>();

        if (glowController != null)
        {
            glowController.DisableGlow();
        }
    }
}