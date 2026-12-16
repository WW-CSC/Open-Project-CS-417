using UnityEngine;
using UnityEngine.Events;

namespace Venatio
{
    /// <summary>
    /// A place the player rises after death. The last one the player walked up to wins.
    /// Put one at each shrine, chapel and stage start. Blue arrow (Z) = the way the player will face.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        public static Transform Current { get; private set; }

        [Tooltip("Make this the respawn point as soon as the scene starts (use on the first one).")]
        public bool setOnStart;
        [Tooltip("Becomes the respawn point when the player's head comes this close. 0 = only by Set().")]
        public float radius = 2.5f;
        public Feedback fx;
        public UnityEvent onSet = new UnityEvent();

        Transform head;

        void Start()
        {
            if (setOnStart) Set();
        }

        void Update()
        {
            if (radius <= 0f || Current == transform) return;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            Vector3 d = head.position - transform.position;
            d.y = 0f;
            if (d.magnitude < radius) Set();
        }

        /// <summary>Hook to Shrine "On Shrine Activated" or a chapel's "On Chapel Saved" if you prefer.</summary>
        public void Set()
        {
            if (Current == transform) return;
            Current = transform;
            Feedback.PlayIf(fx);
            onSet.Invoke();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.75f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.8f);
        }
    }
}
