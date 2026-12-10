using System.Collections.Generic;
using UnityEngine;

public class TrampleMiracleEffect : BaseRadialMiracleEffect {
    private static readonly string[] DefaultTargets = { "Sbilf", "Lupo Mannaro" };
    private HashSet<MiracleTarget> pinned;
    protected override bool FollowAnchor => false;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && definition.effectDuration > 0f;

    protected override bool IsEligible(MiracleTarget target) {
        if (target == Context.PlayerTarget || target.isPlayer) { return false; }
        return MatchesTarget(target.targetId,
            definition.effectTargets == null || definition.effectTargets.Length == 0 ? DefaultTargets : definition.effectTargets, false);
    }

    protected override bool OnCast() {
        pinned = GetAffectedEntities();
        foreach (MiracleTarget target in pinned) {
            if (target && target.isActiveAndEnabled) { target.SetPinned(this, true); }
        }
        return true;
    }

    protected override void OnEffectEnded() {
        if (pinned == null) { return; }
        foreach (MiracleTarget target in pinned) { if (target) { target.SetPinned(this, false); } }
        pinned.Clear();
    }
}
