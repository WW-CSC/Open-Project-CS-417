using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// A lead ball, a blessed ball or a drop of holy water. The damage it does is decided by HitRules;
    /// on top of that it pushes the monster back and staggers it (Knockback).
    ///
    /// The ball's real momentum (about 15 g at 200 m/s) would move a person barely 4 cm. What a person
    /// actually does when hit is flinch and stagger back about a step, so that is what the defaults are:
    /// 0.35 m and a third of a second. For the blunderbuss, give each pellet its own push
    /// (e.g. 0.25 m): the pellets that land add up, so a close shot throws a monster back a metre or more.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        public ProjectileKind kind = ProjectileKind.Lead;
        public float life = 4f;
        [Tooltip("Destroy on hitting anything, not only monsters (holy water).")]
        public bool dieOnAnyHit;

        [Header("Knockback")]
        [Tooltip("Metres a monster is pushed back by one hit.")]
        public float knockback = 0.35f;
        [Tooltip("Seconds it stands staggered (cannot walk or attack).")]
        public float stagger = 0.35f;

        bool spent;
        Rigidbody rb;
        Vector3 lastVelocity;

        void Awake() { rb = GetComponent<Rigidbody>(); }

        void FixedUpdate() { if (rb != null) lastVelocity = rb.linearVelocity; }

        void Start()
        {
            Destroy(gameObject, life);
        }

        void OnCollisionEnter(Collision c)
        {
            if (spent) return;
            IHittable target = c.collider.GetComponentInParent<IHittable>();
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            if (target != null)
            {
                spent = true;
                MonsterKind mk = c.collider.GetComponentInParent<MonsterKind>();
                HitRules.Apply(kind, mk != null ? mk.kind : Monster.Any, target, point);
                if (knockback > 0f || stagger > 0f)
                {
                    Vector3 dir = lastVelocity.sqrMagnitude > 0.01f ? lastVelocity : transform.forward;
                    Knockback.Push(c.collider.gameObject, dir, knockback, stagger);
                }
                Destroy(gameObject);
                return;
            }
            if (dieOnAnyHit)
            {
                spent = true;
                Destroy(gameObject);
            }
        }
    }
}
