using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Dipping the ball tube in holy water (the flask's mouth, or a well's bucket).
    /// Runs the blessing recipe (Charger + Holy Water → Blessed Charger).
    /// Errors: dipping an already-blessed charger; dipping in an unconsecrated well.
    /// </summary>
    public class BlessStation : MonoBehaviour
    {
        public HitboxVerb zone;
        public CraftStation recipe;
        [Tooltip("Set for a well's bucket: then the well must be consecrated.")]
        public HolyWell well;

        public Feedback fxBlessGlow;
        public Feedback errAlreadyBlessed;
        public Feedback errUnconsecrated;

        void OnEnable() { if (zone != null) zone.Hit += OnDip; }
        void OnDisable() { if (zone != null) zone.Hit -= OnDip; }

        void OnDip(GameObject go)
        {
            var c = go.GetComponentInParent<Charger>();
            if (c == null || c.Spent) return;
            if (well != null && !well.Consecrated) { Feedback.PlayIf(errUnconsecrated); return; }

            // The water does not stir: this charger is already blessed.
            if (c.blessed) { Feedback.PlayIf(errAlreadyBlessed); return; }

            if (c.physical)
            {
                // Mark it first, so the ChargerRack never sees one blessed charger "missing" and spawns another.
                c.SetBlessed(true);
                if (recipe != null && !recipe.TryCraft()) { c.SetBlessed(false); return; }
                Feedback.PlayIf(fxBlessGlow);
                return;
            }

            if (recipe == null || recipe.TryCraft())
            {
                c.Refresh();
                Feedback.PlayIf(fxBlessGlow);
            }
        }
    }
}
