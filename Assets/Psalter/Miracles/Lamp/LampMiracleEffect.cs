using System.Collections.Generic;
using UnityEngine;

public class LampMiracleEffect : BaseRadialMiracleEffect {
    [SerializeField] private Light lampLight;
    private LampMiracleEffectDefinition LampDefinition => definition as LampMiracleEffectDefinition;
    private HashSet<MiracleTarget> litTargets = new HashSet<MiracleTarget>();
    protected override Transform GetAnchor(MiracleCastContext context) => context.BookOrigin;
    protected override Vector3 EffectCenter => lampLight ? lampLight.transform.position : base.EffectCenter;
    protected override bool ValidateDefinition() => base.ValidateDefinition() && LampDefinition &&
        definition.effectDuration > 0f && LampDefinition.lightIntensity >= 0f;

    protected override bool OnCast() {
        if (!lampLight || !lampLight.gameObject.activeInHierarchy) { lampLight = GetComponentInChildren<Light>(); }
        if (!lampLight) {
            lampLight = gameObject.AddComponent<Light>();
            lampLight.color = new Color(1f, 0.8f, 0.45f);
        }
        lampLight.type = LightType.Point;
        lampLight.range = RadialDefinition.effectRadius;
        lampLight.intensity = LampDefinition.lightIntensity;
        lampLight.enabled = true;
        return true;
    }

    protected override void OnEffectEnded() {
        if (lampLight) { lampLight.enabled = false; }
    }
}
