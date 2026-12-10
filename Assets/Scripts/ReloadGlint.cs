using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Signifier for the reload openings: makes the butt-lid ring and the fore-cap ring pulse
    /// a dull brass glow while the magazine is empty (or low), and stop once it is loaded.
    /// Put it on the pistol; drag the brass ring renderers in. Their material needs Emission on.
    /// </summary>
    public class ReloadGlint : MonoBehaviour
    {
        public Renderer[] rings;
        [Tooltip("Pulse while Loaded Rounds is at or below this.")]
        public int lowAt = 0;
        public Color glow = new Color(1f, 0.72f, 0.3f);
        public float strength = 1.2f;
        public float speed = 2.5f;

        ResourceManager rm;
        MaterialPropertyBlock mpb;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        void Start()
        {
            rm = ResourceManager.Find();
            mpb = new MaterialPropertyBlock();
            foreach (var r in rings) if (r != null) r.material.EnableKeyword("_EMISSION");
        }

        void Update()
        {
            bool low = rm != null && rm.Get(Res.LoadedRounds) <= lowAt;
            float k = low ? (0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI)) * strength : 0f;
            foreach (var r in rings)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(Emission, glow * k);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
