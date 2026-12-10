using UnityEngine;

[CreateAssetMenu(fileName = "RadialMiracleEffectDefinition", menuName = "TheHunt/RadialMiracleEffectDefinition")]
public class RadialMiracleEffectDefinition : BaseMiracleEffectDefinition {
    // Local offset in metres from the selected cast anchor, ignoring its scale.
    public Vector3 effectCenter;
    [Min(0.01f)] public float effectRadius = 3f;
    public LayerMask targetLayers = ~0;
}
