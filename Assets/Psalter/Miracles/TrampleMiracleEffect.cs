using UnityEngine;

/*
Deal a certain amount of damage to mobs within a certain radius of the player
*/
public class TrampleMiracleEffect : BaseMiracleEffect {
    [SerializeField] private float trampleRadius;
    [SerializeField] private float trampleDamage;
    private GameObject? ring = null;

    public override void Cast() {
        Debug.Log("TrampleMiracleEffect: Placeholder cast");
    }


    void Awake() {
        for (int i = 0; i < transform.childCount; i++) {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == "ring") { ring = child; break; }
        }
        if (ring) {
            ring.transform.localScale = new Vector3(trampleRadius, trampleRadius, trampleRadius);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update() {
        
    }
}
