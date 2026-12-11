using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// A weapon that can be blessed for a while (the morning star). Holy water splashed on its
    /// blessZone blesses it; an unblessed strike rings dull.
    /// </summary>
    public class Blessable : MonoBehaviour
    {
        public bool blessed;
        public float duration = 60f;
        public HitboxVerb blessZone;
        public Renderer glowRenderer;
        public Color glowColor = new Color(1f, 0.75f, 0.3f);
        public Feedback fxBlessed;

        float until;

        void OnEnable() { if (blessZone != null) blessZone.Hit += OnSplashed; }
        void OnDisable() { if (blessZone != null) blessZone.Hit -= OnSplashed; }

        void Start() { Look(); }

        void OnSplashed(GameObject drop) { Bless(); }

        public void Bless()
        {
            bool was = blessed;
            blessed = true;
            until = Time.time + duration;
            if (!was) Feedback.PlayIf(fxBlessed);
            Look();
        }

        void Update()
        {
            if (blessed && Time.time > until)
            {
                blessed = false;
                Look();
            }
        }

        void Look()
        {
            if (glowRenderer == null) return;
            var m = glowRenderer.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", blessed ? glowColor * 1.5f : Color.black);
        }
    }
}
