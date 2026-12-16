using UnityEngine;
using UnityEngine.AI;

namespace Venatio
{
    /// <summary>
    /// Lets Justin's miracles reach Wyatt's monsters: Fire hurts them, Scatter throws them back,
    /// Trample pins them in place, and the Lamp makes the ones that fear it back away.
    /// KitLinker adds this and a MiracleTarget to every Mob it finds; the target's id is the monster kind
    /// ("Husk", "Sbilf", "Strega", "Lupo Mannaro", "Demon"), which is what Justin's miracle assets list.
    /// </summary>
    public class MobMiracleReceiver : MonoBehaviour, IMiracleHealth, IMiracleKnockback
    {
        [Tooltip("Metres of push per unit of Scatter impulse.")]
        public float shoveMetresPerImpulse = 0.2f;
        [Tooltip("How far a monster that fears the Lamp tries to stay from it.")]
        public float fleeDistance = 8f;

        Mob mob;
        NavMeshAgent agent;
        MiracleTarget target;
        bool pinned, fleeing;
        float nextFleePick;

        public bool IsPinned => pinned;

        public static string IdFor(GameObject go)
        {
            var kind = go.GetComponentInParent<MonsterKind>();
            if (kind != null) return kind.kind == Monster.LupoMannaro ? "Lupo Mannaro" : kind.kind.ToString();
            string n = go.name.ToLowerInvariant();
            if (n.Contains("wolf")) return "Lupo Mannaro";
            if (n.Contains("necro") || n.Contains("strega") || n.Contains("witch")) return "Strega";
            if (n.Contains("demon")) return "Demon";
            if (n.Contains("sbilf")) return "Sbilf";
            return "Husk";
        }

        void Awake()
        {
            mob = GetComponent<Mob>();
            agent = GetComponent<NavMeshAgent>();
            // Added after this receiver, Justin's MiracleTarget finds it when it wakes up.
            target = PlayerMiracleReceiver.TargetFor(gameObject);
            if (string.IsNullOrEmpty(target.targetId)) target.targetId = IdFor(gameObject);
        }

        void OnEnable()
        {
            target.pinnedChanged.AddListener(OnPinned);
            target.fleeHolyLightChanged.AddListener(OnFlee);
        }

        void OnDisable()
        {
            target.pinnedChanged.RemoveListener(OnPinned);
            target.fleeHolyLightChanged.RemoveListener(OnFlee);
            if (AgentOk()) agent.isStopped = false;
        }

        bool AgentOk() => agent != null && agent.enabled && agent.isOnNavMesh;

        public void ApplyHealthDelta(float delta)
        {
            if (mob == null) return;
            if (delta < 0f) mob.TakeDamage(-delta);
            else mob.health = Mathf.Min(mob.maxHealth, mob.health + delta);
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            // Scatter's impulse (8 + 1 up) becomes a shove of about 1.6 m and a short stagger.
            Vector3 flat = Vector3.ProjectOnPlane(impulse, Vector3.up);
            Knockback.Push(gameObject, flat, flat.magnitude * shoveMetresPerImpulse, 0.6f);
        }

        void OnPinned(bool on)
        {
            pinned = on;
            if (AgentOk()) agent.isStopped = on;
        }

        void OnFlee(bool on)
        {
            fleeing = on;
            if (!on && AgentOk() && !pinned) agent.isStopped = false;
        }

        void Update()
        {
            if (!AgentOk()) return;
            if (pinned) { agent.isStopped = true; return; }
            if (fleeing && Time.time >= nextFleePick)
            {
                nextFleePick = Time.time + 0.5f;
                Transform light = target.HolyLightSource;
                if (light != null)
                {
                    Vector3 away = transform.position - light.position;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                    Vector3 goal = light.position + away.normalized * fleeDistance;
                    if (NavMesh.SamplePosition(goal, out NavMeshHit hit, 3f, agent.areaMask))
                        agent.SetDestination(hit.position);
                }
            }
        }

        void LateUpdate()
        {
            // Mob.Update sets its destination to the player every frame; while fleeing, keep ours.
            if (fleeing && !pinned && AgentOk() && target.HolyLightSource != null && Time.time < nextFleePick)
            {
                Vector3 away = transform.position - target.HolyLightSource.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f && NavMesh.SamplePosition(transform.position + away.normalized * 3f, out NavMeshHit hit, 3f, agent.areaMask))
                    agent.SetDestination(hit.position);
            }
        }
    }
}
