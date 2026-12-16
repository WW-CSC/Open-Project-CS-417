using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Lets Steven's balls, blade and holy water hurt Wyatt's Mob without changing Mob.cs.
    /// Add next to Mob, together with a MonsterKind. HitRules decides the base damage
    /// (lead 1, blessed 3, ...); it is multiplied here because Mob health is 30.
    /// </summary>
    [RequireComponent(typeof(Mob))]
    public class MobHittable : MonoBehaviour, IHittable
    {
        [Tooltip("Hit-rule damage x this = Mob damage. 10 = lead kills a 30-health husk in 3, blessed in 1.")]
        public float damageScale = 10f;
        public Feedback fxHurt;

        Mob mob;

        void Awake() { mob = GetComponent<Mob>(); }

        public void TakeHit(float amount, bool blessed)
        {
            if (mob == null || amount <= 0f) return;
            if (fxHurt != null) fxHurt.PlayAt(transform.position + Vector3.up);
            mob.TakeDamage(amount * damageScale);
        }
    }
}
