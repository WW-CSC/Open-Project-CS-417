using System;
using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    [Serializable]
    public class HitRule
    {
        public string name = "Lead vs Husk";
        public ProjectileKind projectile = ProjectileKind.Lead;
        public Monster monster = Monster.Husk;
        public float damage = 1f;
        public bool countsAsBlessed;
        [Tooltip("Played at the point of impact (smoke off the hide, blessing sparks, steam).")]
        public Feedback fx;
    }

    /// <summary>
    /// Collision Dynamic Content: the table of what each projectile does to each monster.
    /// One HitRules object per scene. A rule with monster = Any is the fallback for that projectile.
    /// </summary>
    public class HitRules : MonoBehaviour
    {
        public static HitRules Instance { get; private set; }

        public List<HitRule> rules = new List<HitRule>();

        void Awake() { Instance = this; }

        public static void Apply(ProjectileKind p, Monster m, IHittable target, Vector3 point)
        {
            if (Instance == null) Instance = FindAnyObjectByType<HitRules>();
            HitRule rule = null;
            if (Instance != null)
            {
                foreach (var r in Instance.rules)
                    if (r.projectile == p && r.monster == m) { rule = r; break; }
                if (rule == null)
                    foreach (var r in Instance.rules)
                        if (r.projectile == p && r.monster == Monster.Any) { rule = r; break; }
            }

            if (rule == null)
            {
                target.TakeHit(p == ProjectileKind.Lead ? 1f : 3f, p != ProjectileKind.Lead);
                return;
            }
            target.TakeHit(rule.damage, rule.countsAsBlessed);
            if (rule.fx != null) rule.fx.PlayAt(point);
        }
    }
}
