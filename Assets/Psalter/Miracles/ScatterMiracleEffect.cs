using UnityEngine;
/*
Send all mobs within a radius of player flying backward
*/
public class ScatterMiracleEffect : BaseMiracleEffect {
    [SerializeField] private float scatterRadius;
    [SerializeField] private float scatterStrength;
    private GameObject? ring = null;
    public override void Cast() {
        Debug.Log("ScatterMiracleEffect: Placeholder cast");
    }

    void Awake() {
        for (int i = 0; i < transform.childCount; i++) {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == "ring") { ring = child; break; }
        }
        if (ring) {
            ring.transform.localScale = new Vector3(scatterRadius, scatterRadius, scatterRadius);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
