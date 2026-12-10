using UnityEngine;
using UnityEngine.Events;

namespace Venatio
{
    /// <summary>
    /// Tutorial Progression: when the player walks within radius, switches on the next item
    /// (the pistol at the first shrine, the charger at the second, the flask at the third).
    /// Needs no colliders: it measures from the headset.
    /// </summary>
    public class ProximityTrigger : MonoBehaviour
    {
        public float radius = 1.6f;
        public bool once = true;
        public GameObject[] activate;
        public Feedback fx;
        public UnityEvent onEnter = new UnityEvent();

        bool done;
        bool inside;
        Transform head;

        void Update()
        {
            if (done && once) return;
            if (head == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                head = cam.transform;
            }
            Vector3 d = head.position - transform.position;
            d.y = 0f;
            bool nowInside = d.magnitude < radius;
            if (nowInside && !inside)
            {
                foreach (var g in activate) if (g != null) g.SetActive(true);
                Feedback.PlayIf(fx);
                onEnter.Invoke();
                done = true;
            }
            inside = nowInside;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
