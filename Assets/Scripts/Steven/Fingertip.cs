using UnityEngine;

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

        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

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
            if (hand == null) return;
            rb.MovePosition(hand.TransformPoint(localOffset));
            rb.MoveRotation(hand.rotation);
        }
    }
}
