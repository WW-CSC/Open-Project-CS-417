using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// The double charger: a powder bottle (spout) bound to a brass tube of balls. The prop stands for
    /// the top of the player's stock of chargers; it shows gold when the next one is blessed.
    /// Children: "Spout" with VerbKey "ChargerSpout", "Tube" with VerbKey "BallTube".
    /// </summary>
    public class Charger : MonoBehaviour
    {
        public bool blessed;
        public TiltVerb pour;
        public Renderer glowRenderer;
        public Color blessedColor = new Color(1f, 0.78f, 0.3f);

        public KalthoffPistol SeatedIn { get; set; }

        ResourceManager rm;

        void OnEnable() { if (pour != null) pour.Tilted += OnPour; }
        void OnDisable() { if (pour != null) pour.Tilted -= OnPour; }

        void Start()
        {
            rm = ResourceManager.Find();
            if (rm != null) rm.Changed += OnChanged;
            Refresh();
        }

        void OnDestroy() { if (rm != null) rm.Changed -= OnChanged; }

        void OnChanged(Res r, int v, int m)
        {
            if (r == Res.BlessedChargers || r == Res.SpareChargers) Refresh();
        }

        void OnPour()
        {
            if (SeatedIn != null) SeatedIn.PourPowder(this);
        }

        /// <summary>The next charger is blessed whenever the player owns a blessed one.</summary>
        public void Refresh()
        {
            if (rm == null) rm = ResourceManager.Find();
            blessed = rm != null && rm.Get(Res.BlessedChargers) > 0;
            Look();
        }

        public bool HasAny()
        {
            if (rm == null) rm = ResourceManager.Find();
            return rm != null && (rm.Get(Res.SpareChargers) + rm.Get(Res.BlessedChargers)) > 0;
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
