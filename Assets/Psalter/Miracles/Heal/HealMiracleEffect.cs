using UnityEngine;

public class HealMiracleEffect : BaseMiracleEffect {
    private HealMiracleEffectDefinition HealDefinition => definition as HealMiracleEffectDefinition;
    protected override Transform GetAnchor(MiracleCastContext context) => context.PlayerOrigin;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && HealDefinition &&
        definition.effectHealthDelta > 0f && HealDefinition.fidesCost >= 0f;

    // Healing is immediate. A nonzero duration only gives optional VFX time to play.
    protected override bool OnCast() {
        MiracleTarget player = Context.PlayerTarget;
        if (!player || !player.isActiveAndEnabled || !player.TryHeal(definition.effectHealthDelta, HealDefinition.fidesCost)) {
            Debug.LogWarning("Heal: Player health/Fides adapter missing, or insufficient Fides.", this);
            return false;
        }
        return true;
    }
}
