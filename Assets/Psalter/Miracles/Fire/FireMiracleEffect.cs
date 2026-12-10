using UnityEngine;
using System.Collections.Generic;

// Deal a signed total amount of damage over the duration to enemies within the radius.
public class FireMiracleEffect : BaseRadialMiracleEffect {
    private float damagePerSecond;
    private readonly HashSet<MiracleTarget> warnedTargets = new HashSet<MiracleTarget>();
    protected override bool ValidateDefinition() => base.ValidateDefinition() && definition.effectHealthDelta < 0f;

    protected override bool OnCast() {
        if (definition.effectDuration == 0f) { ApplyDamage(definition.effectHealthDelta); }
        else { damagePerSecond = definition.effectHealthDelta / definition.effectDuration; }
        return true;
    }

    protected override void OnTick(float deltaTime) { ApplyDamage(damagePerSecond * deltaTime); }

    private void ApplyDamage(float delta) {
        foreach (MiracleTarget target in GetAffectedEntities()) {
            if (target && target.isActiveAndEnabled && !target.ApplyHealthDelta(delta) && warnedTargets.Add(target)) {
                Debug.LogWarning($"{target.name}: Fire needs an IMiracleHealth adapter.", target);
            }
        }
    }
}
