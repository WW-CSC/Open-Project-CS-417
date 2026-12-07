using UnityEngine;
 
namespace Venatio
{
    /// <summary>
    /// Keeps a jointed part (lever, frizzen, cap, lid) locked to the gun until the fingertip comes
    /// near it, then hands it to physics so it can be pushed. Once the finger has left and the part
    /// has stopped moving, it locks again where it is (open or closed).
    /// Use instead of Detach On Play: the part must stay a child of the gun.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class StillUntilTouched : MonoBehaviour
    {
        public string fingerLayer = "Fingertip";
        [Tooltip("How close the fingertip must come to the part's collider to wake it, in metres.")]
        public float wakeMargin = 0.03f;
        [Tooltip("Seconds the part must be still, with the finger away, before it locks again.")]
        public float sleepAfter = 0.4f;
 
        Rigidbody rb;
        Collider col;
        int mask;
        float stillTime;
        Quaternion lastRot;
        Vector3 lastPos;
 
        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (col == null) col = GetComponentInChildren<Collider>();
            int f = LayerMask.NameToLayer(fingerLayer);
            mask = f >= 0 ? 1 << f : 0;
            if (f < 0) Debug.LogWarning("StillUntilTouched: layer '" + fingerLayer + "' is missing.", this);
            rb.isKinematic = true;
            // Interpolation would hold a locked part in place in the world instead of letting it ride the gun.
            rb.interpolation = RigidbodyInterpolation.None;
            // Joints hang from a locked (kinematic) anchor that rides the gun, never from the gun's own
            // Rigidbody: a locked part jointed straight to the gun would hold the gun up in the air.
            foreach (var j in GetComponents<Joint>())
            {
                if (j.connectedBody == null || j.connectedBody.name == "Joint Anchor") continue;
                j.connectedBody = AnchorFor(j.connectedBody);
            }
            lastRot = transform.localRotation;
            lastPos = transform.localPosition;
        }
 
        void FixedUpdate()
        {
            bool near = FingerNear();
 
            if (rb.isKinematic)
            {
                if (near)
                {
                    rb.isKinematic = false;
                    stillTime = 0f;
                }
                lastRot = transform.localRotation;
                lastPos = transform.localPosition;
                return;
            }
 
            float turned = Quaternion.Angle(lastRot, transform.localRotation);
            float moved = (transform.localPosition - lastPos).magnitude;
            lastRot = transform.localRotation;
            lastPos = transform.localPosition;
 
            bool still = turned < 0.2f && moved < 0.0005f;
            stillTime = (!near && still) ? stillTime + Time.fixedDeltaTime : 0f;
 
            if (stillTime >= sleepAfter)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }
 
        static Rigidbody AnchorFor(Rigidbody body)
        {
            Transform t = body.transform.Find("Joint Anchor");
            if (t == null)
            {
                t = new GameObject("Joint Anchor").transform;
                t.SetParent(body.transform, false);
            }
            var a = t.GetComponent<Rigidbody>();
            if (a == null) a = t.gameObject.AddComponent<Rigidbody>();
            a.isKinematic = true;
            a.useGravity = false;
            a.interpolation = RigidbodyInterpolation.None;
            return a;
        }
 
        bool FingerNear()
        {
            if (col == null || mask == 0) return false;
            Bounds b = col.bounds;
            return Physics.CheckBox(b.center, b.extents + Vector3.one * wakeMargin, Quaternion.identity,
                mask, QueryTriggerInteraction.Collide);
        }
    }
}
 