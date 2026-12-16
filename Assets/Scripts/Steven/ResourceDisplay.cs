using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Shows a resource on the body, never on a HUD.
    /// ShowFirstN: bottles on the bandolier. DarkenAfterN: rosary beads. ScaleY: water in the flask.
    ///
    /// The beads or bottles are lit in proportion to the resource, so 10 beads read the same whether
    /// the ResourceManager counts health out of 10 or out of 50 (Level 1 uses 50).
    ///
    /// Swapping in a new model (the Blender rosary): give each bead its own object and name them so
    /// they sort in order (Ave_01 ... Ave_10), put the model under the Beads object, and set
    /// Name Prefix to "Ave". The display finds every renderer whose name starts with the prefix,
    /// at any depth, so the model's own hierarchy does not matter. Or drag the beads into Items by hand.
    /// </summary>
    public class ResourceDisplay : MonoBehaviour
    {
        public enum Mode { ShowFirstN, DarkenAfterN, ScaleY }

        public Res resource = Res.Health;
        public Mode mode = Mode.DarkenAfterN;
        [Tooltip("Defaults to this object.")]
        public Transform target;
        [Tooltip("Only the first N items count (-1 = all). The rosary uses 10 so the coral Pater bead stays lit.")]
        public int maxChildren = -1;
        public Color darkColor = new Color(0.08f, 0.05f, 0.04f);

        [Header("Which objects are the beads")]
        [Tooltip("Set by hand to choose the beads exactly, in order. Leave empty to find them.")]
        public Renderer[] items = new Renderer[0];
        [Tooltip("Find renderers at any depth whose object name starts with this (\"Ave\" for the rosary), sorted by name. Empty = the target's direct children, as before.")]
        public string namePrefix = "";

        [Header("Reading")]
        [Tooltip("Light the beads in proportion to value / max. Off = one bead per point, as before.")]
        public bool proportional = true;
        [Tooltip("Lit beads glow a little (needs an emissive material, e.g. URP Lit).")]
        public Color litGlow = new Color(0f, 0f, 0f);

        ResourceManager rm;
        Vector3 baseScale;
        Renderer[] beads = new Renderer[0];
        Color[] baseColors = new Color[0];
        MaterialPropertyBlock block;
        int lastLit = -1;

        void Start()
        {
            if (target == null) target = transform;
            baseScale = target.localScale;
            block = new MaterialPropertyBlock();
            Collect();

            rm = ResourceManager.Find();
            if (rm != null)
            {
                rm.Changed += OnChanged;
                Apply(rm.Get(resource), rm.Max(resource));
            }
        }

        void OnDestroy()
        {
            if (rm != null) rm.Changed -= OnChanged;
        }

        /// <summary>Find the beads again (call after swapping the model at runtime).</summary>
        public void Collect()
        {
            var list = new List<Renderer>();
            if (items != null && items.Length > 0)
            {
                foreach (var r in items) if (r != null) list.Add(r);
            }
            else if (!string.IsNullOrEmpty(namePrefix))
            {
                foreach (var r in target.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith(namePrefix, System.StringComparison.OrdinalIgnoreCase)) list.Add(r);
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            }
            else
            {
                for (int i = 0; i < target.childCount; i++)
                    list.Add(target.GetChild(i).GetComponentInChildren<Renderer>());
            }
            if (maxChildren >= 0 && list.Count > maxChildren) list.RemoveRange(maxChildren, list.Count - maxChildren);

            beads = list.ToArray();
            baseColors = new Color[beads.Length];
            for (int i = 0; i < beads.Length; i++)
                if (beads[i] != null) baseColors[i] = BaseColor(beads[i]);
            lastLit = -1;
        }

        static Color BaseColor(Renderer r)
        {
            var m = r.sharedMaterial;
            if (m == null) return Color.white;
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            return Color.white;
        }

        void OnChanged(Res r, int value, int max)
        {
            if (r == resource) Apply(value, max);
        }

        int LitCount(int value, int max)
        {
            int n = beads.Length;
            if (!proportional || max <= 0) return Mathf.Clamp(value, 0, n);
            if (value <= 0) return 0;
            // Any health left keeps at least one bead lit; full health lights them all.
            return Mathf.Clamp(Mathf.CeilToInt((float)value / max * n - 0.001f), 1, n);
        }

        void Apply(int value, int max)
        {
            switch (mode)
            {
                case Mode.ShowFirstN:
                {
                    int lit = LitCount(value, max);
                    for (int i = 0; i < beads.Length; i++)
                        if (beads[i] != null) beads[i].gameObject.SetActive(i < lit);
                    break;
                }
                case Mode.DarkenAfterN:
                {
                    int lit = LitCount(value, max);
                    if (lit == lastLit) return;
                    lastLit = lit;
                    for (int i = 0; i < beads.Length; i++)
                    {
                        var r = beads[i];
                        if (r == null) continue;
                        Color c = i < lit ? baseColors[i] : darkColor;
                        r.GetPropertyBlock(block);
                        block.SetColor("_BaseColor", c);
                        block.SetColor("_Color", c);
                        if (litGlow.maxColorComponent > 0f) block.SetColor("_EmissionColor", i < lit ? litGlow : Color.black);
                        r.SetPropertyBlock(block);
                    }
                    break;
                }
                case Mode.ScaleY:
                {
                    float k = max > 0 ? Mathf.Max(0.02f, (float)value / max) : 0.02f;
                    target.localScale = new Vector3(baseScale.x, baseScale.y * k, baseScale.z);
                    break;
                }
            }
        }
    }
}
