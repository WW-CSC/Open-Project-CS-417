using UnityEngine;
/*
Heal the player a certain amount over a certain amount of time
*/
public class HealMiracleEffect : BaseMiracleEffect {
    [SerializeField] private float healTime;
    [SerializeField] private float healAmount;
    public override void Cast() {
        Debug.Log("HealMiracleEffect: Placeholder cast");
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update() {
        
    }
}
