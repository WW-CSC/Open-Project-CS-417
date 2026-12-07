using UnityEngine;

public class ShieldMiracleEffect : BaseMiracleEffect {
    [SerializeField] private Vector3 offset = new Vector3(.6f, 0f, 0f);
    [SerializeField] private Vector3 size = new Vector3(0.6f, 0.8f, 0.06f);
    [SerializeField] private Color shieldColor = new Color(1f, 0.72f, 0.16f);
    [SerializeField] private Color crossColor = new Color(0.65f, 0.04f, 0.03f);
    [SerializeField, Min(1)] private int maxHits = 3;
    public int HitsRemaining { get; private set; }
    private bool cast = false;

    public override void Cast() {
        if (cast) { return; }
        cast = true;
        HitsRemaining = Mathf.Max(1, maxHits);
    }

    // Call this from the combat system only when a hit actually meets the shield
    public bool TryBlockHit() {
        if (!cast || !isActiveAndEnabled || HitsRemaining <= 0) { return false; }
        HitsRemaining--;
        if (HitsRemaining == 0) {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        return true;
    }
}
