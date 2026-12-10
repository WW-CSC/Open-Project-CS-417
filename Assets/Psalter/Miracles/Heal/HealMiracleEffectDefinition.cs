using UnityEngine;

[CreateAssetMenu(fileName = "HealEffectDefinition", menuName = "TheHunt/Effects/Heal")]
public class HealMiracleEffectDefinition : BaseMiracleEffectDefinition {
    [Min(0f)] public float fidesCost = 1f;
}
