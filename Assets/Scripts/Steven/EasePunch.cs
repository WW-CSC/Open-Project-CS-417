using UnityEngine;

namespace Venatio
{
    /// <summary>Motion ease: kicks a visual out and eases it back (recoil, lever snap). Put it on a visual child, never on a Rigidbody.</summary>
    public class EasePunch : MonoBehaviour
    {
        [Tooltip("Defaults to this object.")]
        public Transform target;
        public Vector3 offset = new Vector3(0f, 0.01f, -0.04f);
        public Vector3 euler = new Vector3(-14f, 0f, 0f);
        public float duration = 0.28f;
        public AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f));

        Vector3 p0;
        Quaternion r0;
        float t = -1f;

        void Awake()
        {
            if (target == null) target = transform;
            p0 = target.localPosition;
            r0 = target.localRotation;
        }

        public void Play() { t = 0f; }

        void LateUpdate()
        {
            if (t < 0f) return;
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            float k = curve.Evaluate(Mathf.Clamp01(t));
            target.localPosition = p0 + offset * k;
            target.localRotation = r0 * Quaternion.Euler(euler * k);
            if (t >= 1f)
            {
                t = -1f;
                target.localPosition = p0;
                target.localRotation = r0;
            }
        }
    }
}
