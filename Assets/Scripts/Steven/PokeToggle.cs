using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Touch to operate the lock's small parts. The part stays fixed to the gun (kinematic, no joint)
    /// and is moved by script when the fingertip touches it, so nothing jitters or drifts:
    ///  - Momentary (the loading lever): swings open, then springs back by itself.
    ///  - Toggle (frizzen, fore cap, butt lid): each touch opens it or closes it.
    /// The hinge (pivot, axis, limit) or slide (axis, limit) is read from the part's Hinge Joint or
    /// Configurable Joint, which is then removed at Play. The Tilt Verb on the part sees the motion as usual.
    /// Replaces Still Until Touched and Detach On Play on these parts.
    ///
    /// Forgiveness: the part glows warm when the fingertip is close enough to work it, the left
    /// controller ticks when it is worked, and a touch only counts again once the fingertip has
    /// clearly pulled away, so resting a finger on the edge no longer opens and shuts it twice.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PokeToggle : MonoBehaviour
    {
        public enum Kind { Momentary, Toggle }

        public Kind kind = Kind.Toggle;
        [Tooltip("Untick to ignore the fingertip; the part then moves only when something calls Poke() (e.g. a button's On Use).")]
        public bool touchable = true;
        [Tooltip("Degrees for a hinge, metres for a slide. 0 = read it from the joint's limits.")]
        public float openAmount = 0f;
        [Tooltip("Seconds to open or close.")]
        public float moveTime = 0.15f;
        [Tooltip("Momentary only: seconds it stays open before springing back.")]
        public float holdOpen = 0.1f;
        [Tooltip("Seconds after a touch before the next touch counts.")]
        public float cooldown = 0.4f;
        public string fingerLayer = "Fingertip";
        [Tooltip("How close the fingertip must come to the part's collider, in metres.")]
        public float touchMargin = 0.01f;

        [Header("Forgiveness")]
        [Tooltip("After a touch, the fingertip must pull this much further away (metres) before the next touch counts.")]
        public float releaseMargin = 0.02f;
        [Tooltip("The part glows when the fingertip is this close (metres). 0 = no glow.")]
        public float hoverDistance = 0.06f;
        public Color hoverTint = new Color(1f, 0.78f, 0.38f, 1f);
        [Range(0f, 1f)] public float hoverStrength = 0.45f;
        [Tooltip("Haptic tick on the left controller when the part is worked by the fingertip.")]
        [Range(0f, 1f)] public float hapticAmplitude = 0.35f;
        public float hapticDuration = 0.05f;
        [Tooltip("How far the part swings past open before settling (0 = none). Makes it read as sprung metal.")]
        [Range(0f, 0.3f)] public float overshoot = 0.08f;

        public bool IsOpen => target > 0.5f;

        bool slide;
        Vector3 axis = Vector3.right;   // hinge: part-local axis; slide: direction in the parent's space
        Vector3 pivot;                  // part-local hinge point
        Vector3 p0;
        Quaternion r0;
        float t, target, heldFor, nextPoke, settle;
        bool armed = true;
        Collider col;
        int mask;

        Renderer[] rends;
        MaterialPropertyBlock mpb;
        Color[] baseColors;
        int[] colorIds;
        float glow, glowShown = -1f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            var old = GetComponent<StillUntilTouched>();
            if (old != null) Destroy(old);

            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;

            col = GetComponent<Collider>();
            if (col == null) col = GetComponentInChildren<Collider>();
            int f = LayerMask.NameToLayer(fingerLayer);
            mask = f >= 0 ? 1 << f : 0;
            if (f < 0) Debug.LogWarning("PokeToggle: layer '" + fingerLayer + "' is missing.", this);

            float auto = 0f;
            var hinge = GetComponent<HingeJoint>();
            var conf = GetComponent<ConfigurableJoint>();
            if (hinge != null)
            {
                axis = hinge.axis;
                pivot = hinge.anchor;
                if (hinge.useLimits)
                {
                    var l = hinge.limits;
                    auto = Mathf.Abs(l.max) >= Mathf.Abs(l.min) ? l.max : l.min;
                    auto = Mathf.Clamp(auto, -120f, 120f);
                }
                Destroy(hinge);
            }
            else if (conf != null)
            {
                slide = true;
                axis = conf.axis;
                auto = conf.linearLimit.limit;
                Destroy(conf);
            }

            if (slide)
            {
                // Slide along the same axis the Tilt Verb measures, so its trigger value is reached.
                var tilt = GetComponent<TiltVerb>();
                if (tilt != null && tilt.mode == TiltVerb.Mode.Slide) axis = tilt.localAxis;
            }

            if (openAmount == 0f) openAmount = auto != 0f ? auto : (slide ? 0.03f : 75f);
            if (axis.sqrMagnitude < 1e-6f) axis = Vector3.right;
            axis.Normalize();

            p0 = transform.localPosition;
            r0 = transform.localRotation;

            SetupGlow();
        }

        void OnDisable() { glow = 0f; SetGlow(0f); }

        /// <summary>Operate the part as if touched (for buttons or tests).</summary>
        public void Poke()
        {
            nextPoke = Time.time + cooldown;
            if (kind == Kind.Toggle) target = target > 0.5f ? 0f : 1f;
            else { target = 1f; heldFor = 0f; }
        }

        /// <summary>Open or close without toggling (does nothing if it is already there).</summary>
        public void SetOpen(bool open)
        {
            if (kind == Kind.Momentary) { if (open) Poke(); return; }
            target = open ? 1f : 0f;
        }

        void Update()
        {
            float d = FingerDistance();

            if (d <= touchMargin)
            {
                // One part per touch: the first part touched blocks the others for a moment.
                if (armed && Time.time >= nextPoke && Time.time >= anyPokeUntil)
                {
                    anyPokeUntil = Time.time + cooldown;
                    armed = false;
                    Poke();
                    Fingertip.Pulse(hapticAmplitude, hapticDuration);
                }
            }
            else if (d > touchMargin + releaseMargin)
            {
                armed = true;
            }

            if (kind == Kind.Momentary && target > 0.5f && t >= 1f)
            {
                heldFor += Time.deltaTime;
                if (heldFor >= holdOpen) target = 0f;
            }

            t = Mathf.MoveTowards(t, target, Time.deltaTime / Mathf.Max(0.01f, moveTime));
            float k = Mathf.SmoothStep(0f, 1f, t);
            if (target > 0.5f && t >= 1f)
            {
                // Once fully open, swing a little past and settle, like a sprung metal cover.
                if (settle < 1f) settle = Mathf.Min(1f, settle + Time.deltaTime / Mathf.Max(0.01f, moveTime * 1.5f));
                k += overshoot * 2f * Mathf.Sin(Mathf.PI * settle) * (1f - settle);
            }
            else settle = 0f;
            Apply(k);

            // Glow while the fingertip is in reach and the part is ready to be worked.
            float want = 0f;
            if (hoverDistance > 0f && d < float.MaxValue)
                want = 1f - Mathf.Clamp01((d - touchMargin) / Mathf.Max(0.001f, hoverDistance - touchMargin));
            if (!armed) want *= 0.35f;
            glow = Mathf.MoveTowards(glow, want, Time.deltaTime * 8f);
            SetGlow(glow);
        }

        void Apply(float k)
        {
            if (slide)
            {
                transform.localPosition = p0 + axis * (openAmount * k);
                return;
            }
            Vector3 s = Vector3.Scale(transform.localScale, pivot);
            Quaternion rot = r0 * Quaternion.AngleAxis(openAmount * k, axis);
            transform.localRotation = rot;
            transform.localPosition = p0 + r0 * s - rot * s;
        }

        // ---------------- fingertip ----------------

        static float anyPokeUntil;
        static readonly Collider[] hits = new Collider[4];

        /// <summary>Gap between the fingertip and the part in metres, or float.MaxValue if it is out of reach.</summary>
        float FingerDistance()
        {
            if (!touchable || col == null || mask == 0 || !col.enabled) return float.MaxValue;
            float reach = Mathf.Max(touchMargin + releaseMargin, hoverDistance) + 0.03f;
            Bounds b = col.bounds;
            int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * reach, hits,
                Quaternion.identity, mask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var tip = hits[i];
                if (tip == null || !tip.enabled) continue;
                Vector3 c = tip.bounds.center;
                float r = tip.bounds.extents.x;
                Vector3 onPart = col.ClosestPoint(c);
                best = Mathf.Min(best, Mathf.Max(0f, (onPart - c).magnitude - r));
            }
            return best;
        }

        // ---------------- glow ----------------

        void SetupGlow()
        {
            rends = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            baseColors = new Color[rends.Length];
            colorIds = new int[rends.Length];
            for (int i = 0; i < rends.Length; i++)
            {
                var m = rends[i].sharedMaterial;
                colorIds[i] = 0;
                baseColors[i] = Color.white;
                if (m == null) continue;
                if (m.HasProperty(BaseColorId)) { colorIds[i] = BaseColorId; baseColors[i] = m.GetColor(BaseColorId); }
                else if (m.HasProperty(ColorId)) { colorIds[i] = ColorId; baseColors[i] = m.GetColor(ColorId); }
            }
        }

        void SetGlow(float k)
        {
            if (rends == null || Mathf.Abs(k - glowShown) < 0.01f) return;
            glowShown = k;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || colorIds[i] == 0) continue;
                // Only our colour is touched, so other scripts' property-block values (ReloadGlint) survive.
                Color c = Color.Lerp(baseColors[i], hoverTint, hoverStrength * Mathf.Clamp01(k));
                c.a = baseColors[i].a;
                rends[i].GetPropertyBlock(mpb);
                mpb.SetColor(colorIds[i], c);
                rends[i].SetPropertyBlock(mpb);
            }
        }
    }
}
