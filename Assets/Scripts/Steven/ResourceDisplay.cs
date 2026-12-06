using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Shows a resource on the body, never on a HUD.
    /// ShowFirstN: bottles on the bandolier. DarkenAfterN: rosary beads. ScaleY: water in the flask.
    /// </summary>
    public class ResourceDisplay : MonoBehaviour
    {
        public enum Mode { ShowFirstN, DarkenAfterN, ScaleY }

        public Res resource = Res.Health;
        public Mode mode = Mode.DarkenAfterN;
        [Tooltip("Defaults to this object.")]
        public Transform target;
        [Tooltip("Only the first N children count (-1 = all). The rosary uses 10 so the coral Pater bead stays lit.")]
        public int maxChildren = -1;
        public Color darkColor = new Color(0.08f, 0.05f, 0.04f);

        ResourceManager rm;
        Vector3 baseScale;
        Renderer[] childRenderers;
        Color[] baseColors;

        void Start()
        {
            if (target == null) target = transform;
            baseScale = target.localScale;

            int n = target.childCount;
            if (maxChildren >= 0) n = Mathf.Min(n, maxChildren);
            childRenderers = new Renderer[n];
            baseColors = new Color[n];
            for (int i = 0; i < n; i++)
            {
                childRenderers[i] = target.GetChild(i).GetComponentInChildren<Renderer>();
                if (childRenderers[i] != null) baseColors[i] = childRenderers[i].material.color;
            }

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

        void OnChanged(Res r, int value, int max)
        {
            if (r == resource) Apply(value, max);
        }

        void Apply(int value, int max)
        {
            switch (mode)
            {
                case Mode.ShowFirstN:
                    for (int i = 0; i < childRenderers.Length; i++)
                        target.GetChild(i).gameObject.SetActive(i < value);
                    break;
                case Mode.DarkenAfterN:
                    for (int i = 0; i < childRenderers.Length; i++)
                        if (childRenderers[i] != null)
                            childRenderers[i].material.color = i < value ? baseColors[i] : darkColor;
                    break;
                case Mode.ScaleY:
                    float k = max > 0 ? Mathf.Max(0.02f, (float)value / max) : 0.02f;
                    target.localScale = new Vector3(baseScale.x, baseScale.y * k, baseScale.z);
                    break;
            }
        }
    }
}
