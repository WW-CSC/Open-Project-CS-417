using UnityEngine;

[CreateAssetMenu(fileName = "LampEffectDefinition", menuName = "TheHunt/Effects/Lamp")]
public class LampMiracleEffectDefinition : RadialMiracleEffectDefinition {
    [Min(0f)] public float lightIntensity = 2f;
    public string[] fleeTargets = { "Sbilf" };
}
