using UnityEngine;

[CreateAssetMenu(fileName = "ScatterEffectDefinition", menuName = "TheHunt/Effects/Scatter")]
public class ScatterMiracleEffectDefinition : RadialMiracleEffectDefinition {
    // Impulse in N*s for a Rigidbody; custom movement adapters may interpret this differently.
    [Min(0f)] public float knockbackImpulse = 8f;
    [Min(0f)] public float upwardImpulse = 1f;
}
