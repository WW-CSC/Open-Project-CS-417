using UnityEngine;

public class TriggerGlow : MonoBehaviour
{
    public GameObject makeglow;
    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (makeglow == null) return;

        if (makeglow.TryGetComponent<Lureglow>(out var lureGlow))
        {
            lureGlow.StartLureGlow();
        }

    }
}
