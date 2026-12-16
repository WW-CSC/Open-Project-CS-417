using System;
using UnityEngine;

[CreateAssetMenu(fileName = "BaseMiracleEffectDefinition", menuName = "TheHunt/BaseMiracleEffectDefinition")]
public class BaseMiracleEffectDefinition : ScriptableObject {
    // Seconds; zero means instantaneous, except Shield (until its charges run out).
    [Min(0f)] public float effectDuration;
    // Signed total health change: positive heals, negative damages.
    public float effectHealthDelta;
    // Optional visual-only prefab. The runtime prefab is BaseMiracleDefinition.effect.
    public GameObject effectPrefab;
    // Exact MiracleTarget IDs (case-insensitive). Empty means all eligible non-player targets.
    public string[] effectTargets = Array.Empty<string>();
    public bool affectsPlayer;
}
