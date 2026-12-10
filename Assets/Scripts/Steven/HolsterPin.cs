using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Pins a grabbable to a holster point on the body (right hip for the pistol, left hip for the
    /// psalter, a bandolier loop for a charger). Let go of it anywhere and it flies back and rides there.
    ///
    /// "Must Be Equipped First": until the player has put it in the holster once by hand, letting go
    /// just drops it (so it can lie on the cardinal's desk). After that it always returns.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HolsterPin : MonoBehaviour
    {
        [Tooltip("An empty that rides on the body (child of Body Anchor).")]
        public Transform holster;
        public bool startHolstered;
        public bool mustBeEquippedFirst = true;
        [Tooltip("Letting go this close to the holster counts as holstering it.")]
        public float equipRadius = 0.25f;
        [Tooltip("Seconds to fly back to the holster.")]
        public float returnTime = 0.15f;
        [Tooltip("Stop the holstered item from pushing the player's capsule.")]
        public bool ignorePlayerCapsule = true;

        public Feedback fxHolstered;
        public UnityEvent onHolstered = new UnityEvent();
        public UnityEvent onFirstHolstered = new UnityEvent();
        public UnityEvent onDrawn = new UnityEvent();

        public bool IsHolstered { get; private set; }
        public bool Equipped { get; private set; }

        XRGrabInteractable grab;
        Rigidbody rb;
        bool returning;
        float t;
        Vector3 fromPos;
        Quaternion fromRot;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
        }

        void Start()
        {
            if (ignorePlayerCapsule)
            {
                var cc = FindFirstObjectByType<CharacterController>();
                if (cc != null)
                    foreach (var c in GetComponentsInChildren<Collider>(true))
                        if (c != null) Physics.IgnoreCollision(c, cc);
            }
            if (startHolstered) SnapNow();
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrab);
            grab.selectExited.RemoveListener(OnRelease);
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            bool was = IsHolstered;
            IsHolstered = false;
            returning = false;
            if (was) onDrawn.Invoke();
        }

        void OnRelease(SelectExitEventArgs a)
        {
            if (grab.isSelected || holster == null) return;   // still in the other hand
            bool near = Vector3.Distance(transform.position, holster.position) < equipRadius;
            if (Equipped || near || !mustBeEquippedFirst) StartReturn();
        }

        /// <summary>Put it in the holster at once (no flight).</summary>
        public void SnapNow()
        {
            if (holster == null) return;
            Pin();
            transform.SetPositionAndRotation(holster.position, holster.rotation);
            returning = false;
            Arrive();
        }

        /// <summary>Send it back to the holster (for a UnityEvent, or after a scripted hand-over).</summary>
        public void StartReturn()
        {
            if (holster == null) return;
            Pin();
            returning = true;
            t = 0f;
            fromPos = transform.position;
            fromRot = transform.rotation;
        }

        void Pin()
        {
            if (rb == null) return;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        void Arrive()
        {
            IsHolstered = true;
            Feedback.PlayIf(fxHolstered);
            if (!Equipped)
            {
                Equipped = true;
                onFirstHolstered.Invoke();
            }
            onHolstered.Invoke();
        }

        void LateUpdate()
        {
            if (holster == null || grab.isSelected) return;
            if (!returning && !IsHolstered) return;

            if (rb != null && !rb.isKinematic) Pin();   // XRI may have restored it on release

            if (returning)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, returnTime);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                transform.SetPositionAndRotation(Vector3.Lerp(fromPos, holster.position, k),
                                                 Quaternion.Slerp(fromRot, holster.rotation, k));
                if (t >= 1f) { returning = false; Arrive(); }
                return;
            }
            transform.SetPositionAndRotation(holster.position, holster.rotation);
        }
    }
}
