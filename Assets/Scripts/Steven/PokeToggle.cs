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
 
        public bool IsOpen => target > 0.5f;
 
        bool slide;
        Vector3 axis = Vector3.right;   // hinge: part-local axis; slide: direction in the parent's space
        Vector3 pivot;                  // part-local hinge point
        Vector3 p0;
        Quaternion r0;
        float t, target, heldFor, nextPoke;
        bool wasNear;
        Collider col;
        int mask;
 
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
        }
 
        /// <summary>Operate the part as if touched (for buttons or tests).</summary>
        public void Poke()
        {
            nextPoke = Time.time + cooldown;
            if (kind == Kind.Toggle) target = target > 0.5f ? 0f : 1f;
            else { target = 1f; heldFor = 0f; }
        }
 
        void Update()
        {
            bool near = FingerNear();
            // One part per touch: the first part touched blocks the others for a moment.
            if (near && !wasNear && Time.time >= nextPoke && Time.time >= anyPokeUntil)
            {
                anyPokeUntil = Time.time + cooldown;
                Poke();
            }
            wasNear = near;
 
            if (kind == Kind.Momentary && target > 0.5f && t >= 1f)
            {
                heldFor += Time.deltaTime;
                if (heldFor >= holdOpen) target = 0f;
            }
 
            t = Mathf.MoveTowards(t, target, Time.deltaTime / Mathf.Max(0.01f, moveTime));
            Apply(Mathf.SmoothStep(0f, 1f, t));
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
 
        static float anyPokeUntil;
        static readonly Collider[] hits = new Collider[4];
 
        bool FingerNear()
        {
            if (!touchable || col == null || mask == 0 || !col.enabled) return false;
            Bounds b = col.bounds;
            int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * (touchMargin + 0.03f), hits,
                Quaternion.identity, mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var tip = hits[i];
                if (tip == null || !tip.enabled) continue;
                Vector3 c = tip.bounds.center;
                float r = tip.bounds.extents.x;
                Vector3 onPart = col.ClosestPoint(c);
                if ((onPart - c).magnitude - r <= touchMargin) return true;
            }
            return false;
        }
    }
}
 