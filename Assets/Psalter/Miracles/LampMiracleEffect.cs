using UnityEngine;

public class LampMiracleEffect : BaseMiracleEffect {
    [SerializeField] private Color color = new Color(1f, 0.78f, 0.35f);
    [SerializeField, Min(0.1f)] private float range = 5f;
    [SerializeField, Min(0f)] private float intensity = 3f;
    [SerializeField, Min(0.1f)] private float duration = 8f;
    private bool cast = false;

    public override void Cast() {
        if (cast) { return; }
        cast = true;
        Light lamp = gameObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = color;
        lamp.range = Mathf.Max(0.1f, range);
        lamp.intensity = Mathf.Max(0f, intensity);
        Destroy(gameObject, Mathf.Max(0.1f, duration));
    }
}
