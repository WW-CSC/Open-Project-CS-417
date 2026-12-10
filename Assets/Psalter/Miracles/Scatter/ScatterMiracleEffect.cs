using UnityEngine;

public class ScatterMiracleEffect : BaseRadialMiracleEffect {
    private ScatterMiracleEffectDefinition ScatterDefinition => definition as ScatterMiracleEffectDefinition;
    protected override bool FollowAnchor => false;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && ScatterDefinition &&
        ScatterDefinition.knockbackImpulse >= 0f && ScatterDefinition.upwardImpulse >= 0f;

    protected override bool OnCast() {
        foreach (MiracleTarget target in GetAffectedEntities()) {
            if (!target || !target.isActiveAndEnabled) { continue; }
            Vector3 outward = Vector3.ProjectOnPlane(target.transform.position - EffectCenter, Vector3.up);
            if (outward.sqrMagnitude < 0.0001f) { outward = Vector3.ProjectOnPlane(transform.forward, Vector3.up); }
            if (outward.sqrMagnitude < 0.0001f) { outward = Vector3.forward; }
            Vector3 impulse = outward.normalized * ScatterDefinition.knockbackImpulse + Vector3.up * ScatterDefinition.upwardImpulse;
            if (!target.ApplyKnockback(impulse)) {
                Debug.LogWarning($"{target.name}: Scatter needs a knockback adapter or non-kinematic Rigidbody.", target);
            }
        }
        return true;
    }
}
