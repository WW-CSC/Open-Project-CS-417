using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class BaseRadialMiracleEffect : BaseMiracleEffect {
    // Do not redeclare the serialized definition field in a derived class.
    protected RadialMiracleEffectDefinition RadialDefinition => definition as RadialMiracleEffectDefinition;
    protected virtual Vector3 EffectCenter => transform.position;
    protected override Vector3 LocalOffset => RadialDefinition.effectCenter;
    protected override Transform GetAnchor(MiracleCastContext context) => context.PlayerOrigin;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && RadialDefinition && RadialDefinition.effectRadius > 0f;

    protected Collider[] GetOverlaps() {
        return Physics.OverlapSphere(EffectCenter, RadialDefinition.effectRadius,
            RadialDefinition.targetLayers, QueryTriggerInteraction.Collide);
    }

    protected HashSet<MiracleTarget> GetAffectedEntities() => GetAffectedEntities(GetOverlaps());

    protected HashSet<MiracleTarget> GetAffectedEntities(Collider[] hits) {
        var entities = new HashSet<MiracleTarget>();
        foreach (Collider hit in hits) {
            MiracleTarget target = hit.GetComponentInParent<MiracleTarget>();
            if (target && target.isActiveAndEnabled && IsEligible(target)) { entities.Add(target); }
        }
        // The caster may not have a physics collider (e.g. XR rigs).
        MiracleTarget player = Context.PlayerTarget;
        if (player && player.isActiveAndEnabled && IsEligible(player) &&
            (player.transform.position - EffectCenter).sqrMagnitude <= RadialDefinition.effectRadius * RadialDefinition.effectRadius) {
            entities.Add(player);
        }
        return entities;
    }

    protected virtual bool IsEligible(MiracleTarget target) {
        if (target == Context.PlayerTarget || target.isPlayer) { return definition.affectsPlayer; }
        return MatchesTarget(target.targetId, definition.effectTargets, true);
    }

    protected static bool MatchesTarget(string id, string[] ids, bool emptyMatches) {
        if (ids == null || ids.Length == 0) { return emptyMatches; }
        foreach (string candidate in ids) {
            if (!string.IsNullOrWhiteSpace(candidate) && string.Equals(id, candidate, StringComparison.OrdinalIgnoreCase)) { return true; }
        }
        return false;
    }
}
