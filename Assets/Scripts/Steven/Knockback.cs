using UnityEngine;
using UnityEngine.AI;

namespace Venatio
{
    /// <summary>
    /// Pushes a monster back and holds it in place for a moment (a stagger), without hurting it.
    /// Damage is someone else's job (HitRules); this only moves and halts.
    ///
    /// Call Knockback.Push(hitObject, direction, metres, seconds) from anything: a ball, a thrown
    /// charger, a miracle. The component is added to the monster the first time it is pushed.
    /// Pushes add up (a blunderbuss's pellets stack), up to Max Distance.
    ///
    /// The monster slides back along the NavMesh, so it never ends up inside a wall or off the map,
    /// and cannot attack until the stagger is over.
    /// </summary>
    public class Knockback : MonoBehaviour
    {
        [Tooltip("How quickly the slide dies away. Higher = shorter, snappier push.")]
        public float damping = 8f;
        [Tooltip("However many hits land at once, it never slides further than this.")]
        public float maxDistance = 2.5f;
        [Tooltip("1 = normal. Heavier monsters (a demon) take less; lighter ones (a wolf) more. Set by monster kind if left at 0.")]
        public float weightScale = 0f;

        public bool Staggered { get; private set; }

        NavMeshAgent agent;
        Mob mob;
        Rigidbody body;
        MobMiracleReceiver miracles;
        Vector3 velocity;
        float stunUntil;

        /// <summary>Push whatever monster owns this object. Does nothing to things that are not monsters.</summary>
        public static bool Push(GameObject hit, Vector3 direction, float metres, float staggerSeconds)
        {
            if (hit == null) return false;
            GameObject root = null;
            var m = hit.GetComponentInParent<Mob>();
            if (m != null) root = m.gameObject;
            else
            {
                var a = hit.GetComponentInParent<NavMeshAgent>();
                if (a != null) root = a.gameObject;
            }
            if (root == null) return false;
            var k = root.GetComponent<Knockback>();
            if (k == null) k = root.AddComponent<Knockback>();
            k.Apply(direction, metres, staggerSeconds);
            return true;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            mob = GetComponent<Mob>();
            body = GetComponent<Rigidbody>();
            miracles = GetComponent<MobMiracleReceiver>();
            if (weightScale <= 0f) weightScale = WeightFor(gameObject);
        }

        static float WeightFor(GameObject go)
        {
            switch (MobMiracleReceiver.IdFor(go))
            {
                case "Demon": return 0.5f;          // big and heavy: barely moves
                case "Strega": return 0.8f;
                case "Lupo Mannaro": return 1.2f;   // a wolf is light on its feet
                default: return 1f;
            }
        }

        bool AgentOk() => agent != null && agent.enabled && agent.isOnNavMesh;

        public void Apply(Vector3 direction, float metres, float staggerSeconds)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = -transform.forward;
            if (miracles == null) miracles = GetComponent<MobMiracleReceiver>();

            // With exponential slowing, the distance slid is speed / damping.
            velocity += direction.normalized * (metres * weightScale * damping);
            float cap = maxDistance * damping;
            if (velocity.magnitude > cap) velocity = velocity.normalized * cap;

            stunUntil = Mathf.Max(stunUntil, Time.time + staggerSeconds);
            if (mob != null) mob.attackCooldown = Mathf.Max(mob.attackCooldown, staggerSeconds);
            Staggered = true;
            if (AgentOk())
            {
                agent.velocity = Vector3.zero;   // its own walking stops dead
                agent.isStopped = true;
            }
        }

        void Update()
        {
            if (!Staggered) return;

            if (velocity.sqrMagnitude > 0.0001f)
            {
                Vector3 step = velocity * Time.deltaTime;
                if (AgentOk()) agent.Move(step);
                else if (body != null && !body.isKinematic) body.MovePosition(body.position + step);
                else transform.position += step;
                velocity *= Mathf.Exp(-damping * Time.deltaTime);
            }
            else velocity = Vector3.zero;

            if (AgentOk()) agent.isStopped = true;

            if (Time.time >= stunUntil && velocity.sqrMagnitude < 0.01f)
            {
                Staggered = false;
                velocity = Vector3.zero;
                bool pinned = miracles != null && miracles.IsPinned;
                if (AgentOk() && !pinned) agent.isStopped = false;
            }
        }

        void OnDisable()
        {
            Staggered = false;
            velocity = Vector3.zero;
        }
    }
}
