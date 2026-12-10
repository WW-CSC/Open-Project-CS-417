using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// The Father's body below the headset: holds the bandolier, the holsters and the flask.
    /// Follows the head's position at once and its facing lazily, so looking around does not swing the belt.
    /// </summary>
    public class BodyAnchor : MonoBehaviour
    {
        public Transform head;
        public float dropBelowHead = 0.55f;
        [Tooltip("Degrees per second the body turns toward where the head faces.")]
        public float turnSpeed = 120f;
        [Tooltip("The body only starts turning once the head is this many degrees away.")]
        public float deadZone = 35f;

        float yaw;

        void Start()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head != null) yaw = head.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (head == null) return;
            float target = head.eulerAngles.y;
            float delta = Mathf.DeltaAngle(yaw, target);
            if (Mathf.Abs(delta) > deadZone)
                yaw = Mathf.MoveTowardsAngle(yaw, target, turnSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(head.position + Vector3.down * dropBelowHead, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
