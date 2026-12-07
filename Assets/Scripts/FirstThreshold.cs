using UnityEngine;

public class MobThreshold : MonoBehaviour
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
