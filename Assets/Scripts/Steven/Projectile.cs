using UnityEngine;

namespace Venatio
{
    /// <summary>A lead ball, a blessed ball or a drop of holy water. What it does to a monster is decided by HitRules.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        public ProjectileKind kind = ProjectileKind.Lead;
        public float life = 4f;
        [Tooltip("Destroy on hitting anything, not only monsters (holy water).")]
        public bool dieOnAnyHit;

        bool spent;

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
