using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Venatio
{
    /// <summary>
    /// A small solid fingertip that follows the left hand and can push the lock's moving parts
    /// (frizzen, lid, cap, lever) and nothing else: its layer collides only with the Mechanism layer.
    /// Keep it outside the XR Origin; it follows the hand through physics so its pushes are solid.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Fingertip : MonoBehaviour
    {
        public Transform hand;
        [Tooltip("Where the fingertip sits relative to the controller.")]
        public Vector3 localOffset = new Vector3(0f, -0.02f, 0.06f);
        public string fingerLayer = "Fingertip";
        public string mechanismLayer = "Mechanism";

        [Tooltip("The left hand's interactors (Near-Far Interactor, Direct Interactor...). While any of them holds something, the fingertip is off, so carrying the charger to the gun pokes nothing.")]
        public XRBaseInteractor[] sameHandInteractors;

        Rigidbody rb;
        Collider[] cols;

        static Fingertip active;

        /// <summary>A short haptic tick on the fingertip's hand (the lock's parts call this when worked).</summary>
        public static void Pulse(float amplitude, float duration)
        {
            if (active == null || amplitude <= 0f || duration <= 0f || active.sameHandInteractors == null) return;
            foreach (var it in active.sameHandInteractors)
                if (it is XRBaseInputInteractor input) { input.SendHapticImpulse(amplitude, duration); return; }
        }

        void OnEnable() { active = this; }
        void OnDisable() { if (active == this) active = null; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            cols = GetComponentsInChildren<Collider>(true);

            int f = LayerMask.NameToLayer(fingerLayer);
            int m = LayerMask.NameToLayer(mechanismLayer);
            if (f < 0 || m < 0)
            {
                Debug.LogWarning("Fingertip: the layers 'Fingertip' and 'Mechanism' are missing. Add them in Edit > Project Settings > Tags and Layers.");
                return;
            }
            gameObject.layer = f;
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(f, i, i != m);
        }

        void FixedUpdate()
        {
            bool busy = false;
            if (sameHandInteractors != null)
                foreach (var it in sameHandInteractors) if (it != null && it.hasSelection) busy = true;
            foreach (var c in cols) if (c != null) c.enabled = !busy;

            if (hand == null) return;
            rb.MovePosition(hand.TransformPoint(localOffset));
            rb.MoveRotation(hand.rotation);
        }
    }
}