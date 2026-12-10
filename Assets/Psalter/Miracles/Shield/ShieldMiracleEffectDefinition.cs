using UnityEngine;

[CreateAssetMenu(fileName = "ShieldEffectDefinition", menuName = "TheHunt/Effects/Shield")]
public class ShieldMiracleEffectDefinition : BaseMiracleEffectDefinition {
    [Min(1)] public int maxBlows = 3;
}
