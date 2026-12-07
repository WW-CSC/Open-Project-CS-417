using UnityEngine;

public class FirstThreshold : MonoBehaviour
{
    public Mob zombie;
    void Update()
    {
        if (zombie == false)
        {
            ThresholdManager.Complete("1");
        }
    }
}
