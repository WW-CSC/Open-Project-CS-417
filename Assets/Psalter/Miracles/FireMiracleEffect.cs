using UnityEngine;
/*
Deal a certain amount of damage over a certain amount of time to mobs within a certain radius of the player
*/
public class FireMiracleEffect : BaseMiracleEffect {
    [SerializeField] private float totalDamageDealt;
    [SerializeField] private float damageSeconds;
    [SerializeField] private float damageRadius;

    public override void Cast() {
        Debug.Log("FireMiracleEffect: Placeholder cast");
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update() {
        
    }
}
