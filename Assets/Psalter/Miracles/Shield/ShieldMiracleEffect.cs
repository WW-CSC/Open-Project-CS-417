using UnityEngine;
using UnityEngine.Events;

public class ShieldMiracleEffect : BaseMiracleEffect {
    private ShieldMiracleEffectDefinition ShieldDefinition => definition as ShieldMiracleEffectDefinition;
    public int RemainingBlows { get; private set; }
    public float RemainingFraction => ShieldDefinition && ShieldDefinition.maxBlows > 0
        ? (float)RemainingBlows / ShieldDefinition.maxBlows : 0f;
    public UnityEvent<float> remainingChanged = new UnityEvent<float>();

    protected override bool HasLifetime => definition.effectDuration > 0f;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && ShieldDefinition && ShieldDefinition.maxBlows > 0;

    protected override bool OnCast() {
        RemainingBlows = ShieldDefinition.maxBlows;
        remainingChanged.Invoke(RemainingFraction);
        return true;
    }

    // Call once from the confirmed attack/shield collision, before player damage.
    // True means the entire blow was blocked, including the final charge.
    public bool TryBlockHit() {
        if (!IsRunning || RemainingBlows <= 0) { return false; }
        RemainingBlows--;
        remainingChanged.Invoke(RemainingFraction);
        if (RemainingBlows == 0) { EndEffect(); }
        return true;
    }
}
