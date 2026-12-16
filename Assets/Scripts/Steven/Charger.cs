using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// The double charger: a turned wooden powder bottle (spout) bound to a brass tube of ten balls.
    /// Children: "Spout" with VerbKey "ChargerSpout", "Tube" with VerbKey "BallTube".
    ///
    /// Physical (default): this object IS one charger. It carries its own blessed flag and is used up
    /// by one full reload (powder AND balls). A spent charger goes dark, stops counting as a charger
    /// and becomes something to throw (ThrowImpact): a hit knocks a monster back and halts it, no damage.
    /// It clears itself away after a while. The ChargerRack keeps the number of live chargers in step
    /// with SpareChargers / BlessedChargers.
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

        [Tooltip("While seated in the butt, a charger tipped this many degrees short of the pour angle still pours.")]
        public float pourSlack = 10f;

        [Header("When spent")]
        [Tooltip("On: a spent charger stays as a dark, throwable husk. Off: it vanishes, as before.")]
        public bool keepWhenSpent = true;
        [Tooltip("How dark a spent charger gets (1 = unchanged, 0 = black).")]
        [Range(0f, 1f)] public float spentBrightness = 0.18f;
        [Tooltip("Seconds a spent charger lies around, once let go, before it is cleared away.")]
        public float spentLifetime = 120f;
        [Tooltip("Optional: played when a thrown spent charger hits a monster.")]
        public Feedback fxThud;

        [Header("State (read only)")]
        public bool powderSpent;
        public bool ballsSpent;

        public KalthoffPistol SeatedIn { get; set; }
        public bool HasPowder => !physical || !powderSpent;
        public bool HasBalls => !physical || !ballsSpent;
        /// <summary>Used up and now only good for throwing.</summary>
        public bool Spent { get; private set; }

        ResourceManager rm;
        XRGrabInteractable grab;
        float clearAt = float.MaxValue;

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
            if (!physical || Spent) return;
            powderSpent = true;
            ballsSpent = true;
            if (fxEmptied != null) fxEmptied.PlayAt(transform.position);
            All.Remove(this);
            if (!keepWhenSpent) { Destroy(gameObject); return; }

            Spent = true;
            blessed = false;
            SeatedIn = null;
            Darken();

            // No longer loot: off the bandolier, no outline, free to fly when thrown.
            var pin = GetComponent<HolsterPin>();
            if (pin != null) Destroy(pin);
            var outline = GetComponent<Outliner>();
            if (outline != null) Destroy(outline);
            grab = GetComponent<XRGrabInteractable>();
            if (grab != null) grab.throwOnDetach = true;
            var toss = GetComponent<ThrowImpact>();
            if (toss == null) toss = gameObject.AddComponent<ThrowImpact>();
            if (toss.fxThud == null) toss.fxThud = fxThud;
            if (grab == null || !grab.isSelected)
            {
                var rb = GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
                clearAt = Time.time + spentLifetime;
            }
        }

        void Update()
        {
            if (!Spent)
            {
                KeepPouring();
                return;
            }
            if (grab != null && grab.isSelected) { clearAt = Time.time + spentLifetime; return; }
            if (Time.time >= clearAt) Destroy(gameObject);
        }

        float nextPourTry;

        // The tip is a one-shot event, so a tip that came too early (lid still opening, spout not yet in)
        // was lost until the charger was turned upright again. Now, while it sits in the butt tipped
        // far enough, it keeps trying a couple of times a second until the powder is in.
        void KeepPouring()
        {
            if (pour == null || SeatedIn == null || !HasPowder || SeatedIn.PowderIn) return;
            if (pour.Current > pour.triggerValue + pourSlack) return;
            if (pour.requireHeld != null && !pour.requireHeld.isSelected) return;
            if (Time.time < nextPourTry) return;
            nextPourTry = Time.time + 0.5f;
            SeatedIn.PourPowder(this);
        }

        void Darken()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var m = r.sharedMaterial;
                Color c = Color.white;
                if (m != null && m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                else if (m != null && m.HasProperty("_Color")) c = m.GetColor("_Color");
                Color dark = new Color(c.r * spentBrightness, c.g * spentBrightness, c.b * spentBrightness, c.a);
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", dark);
                block.SetColor("_Color", dark);
                block.SetColor("_EmissionColor", Color.black);
                r.SetPropertyBlock(block);
            }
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
            if (glowRenderer == null || Spent) return;
            var m = glowRenderer.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", blessed ? blessedColor * 1.5f : Color.black);
        }
    }
}
