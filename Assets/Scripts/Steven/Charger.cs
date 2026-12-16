using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// The double charger: a turned wooden powder bottle (spout) bound to a brass tube of ten balls.
    /// Children: "Spout" with VerbKey "ChargerSpout", "Tube" with VerbKey "BallTube".
    ///
    /// Physical (default): this object IS one charger. It carries its own blessed flag, is used up
    /// by one full reload (powder AND balls), and is destroyed afterwards. The ChargerRack keeps the
    /// number of physical chargers in step with SpareChargers / BlessedChargers.
    /// Not physical (the old prop): stands for the top of the player's stock and never runs out.
    /// </summary>
    public class Charger : MonoBehaviour
    {
        public static readonly List<Charger> All = new List<Charger>();

        [Tooltip("On: this object is one charger, used up by a reload. Off: the old endless prop.")]
        public bool physical = true;
        public bool blessed;
        public TiltVerb pour;
        public Renderer glowRenderer;
        public Color blessedColor = new Color(1f, 0.78f, 0.3f);
        [Tooltip("Optional: plays where the charger was when it is used up.")]
        public Feedback fxEmptied;

        [Header("State (read only)")]
        public bool powderSpent;
        public bool ballsSpent;

        public KalthoffPistol SeatedIn { get; set; }
        public bool HasPowder => !physical || !powderSpent;
        public bool HasBalls => !physical || !ballsSpent;

        ResourceManager rm;

        void Awake() { All.Add(this); }

        void OnEnable() { if (pour != null) pour.Tilted += OnPour; }
        void OnDisable() { if (pour != null) pour.Tilted -= OnPour; }

        void Start()
        {
            rm = ResourceManager.Find();
            if (rm != null) rm.Changed += OnChanged;
            Refresh();
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (rm != null) rm.Changed -= OnChanged;
        }

        void OnChanged(Res r, int v, int m)
        {
            if (physical) return;
            if (r == Res.BlessedChargers || r == Res.SpareChargers) Refresh();
        }

        void OnPour()
        {
            if (SeatedIn != null) SeatedIn.PourPowder(this);
        }

        /// <summary>Old prop: blessed whenever the player owns a blessed charger. Physical: just redraws.</summary>
        public void Refresh()
        {
            if (!physical)
            {
                if (rm == null) rm = ResourceManager.Find();
                blessed = rm != null && rm.Get(Res.BlessedChargers) > 0;
            }
            Look();
        }

        public void SetBlessed(bool b)
        {
            blessed = b;
            Look();
        }

        public bool HasAny()
        {
            if (physical) return HasPowder || HasBalls;
            if (rm == null) rm = ResourceManager.Find();
            return rm != null && (rm.Get(Res.SpareChargers) + rm.Get(Res.BlessedChargers)) > 0;
        }

        /// <summary>Called by the pistol when a reload from this charger is complete.</summary>
        public void UseUp()
        {
            if (!physical) return;
            powderSpent = true;
            ballsSpent = true;
            if (fxEmptied != null) fxEmptied.PlayAt(transform.position);
            All.Remove(this);
            Destroy(gameObject);
        }

        /// <summary>How many usable physical chargers exist right now, blessed or plain.</summary>
        public static int CountLive(bool wantBlessed)
        {
            int n = 0;
            foreach (var c in All)
                if (c != null && c.physical && c.blessed == wantBlessed && c.HasAny()) n++;
            return n;
        }

        void Look()
        {
            if (glowRenderer == null) return;
            var m = glowRenderer.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", blessed ? blessedColor * 1.5f : Color.black);
        }
    }
}
