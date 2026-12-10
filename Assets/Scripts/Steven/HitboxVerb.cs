using System;
using UnityEngine;
using UnityEngine.Events;

namespace Venatio
{
    /// <summary>
    /// Hitbox Verb Content. A trigger zone that does something when the right thing enters it.
    /// Two kinds:
    ///  - Key zone (hitMonsters off): fires when a VerbKey with requiredKey enters (seating a charger,
    ///    touching a shrine, dipping a ball tube).
    ///  - Strike zone (hitMonsters on): fires when it enters a monster fast enough, and hurts it
    ///    (dagger, bayonet, morning star).
    /// The zone needs a Collider with Is Trigger ticked, and a Rigidbody on it or on a parent.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HitboxVerb : MonoBehaviour
    {
        public string verbName = "Verb";

        [Header("Key zone")]
        [Tooltip("Empty = any VerbKey.")]
        public string requiredKey = "Hand";

        [Header("Strike zone")]
        public bool hitMonsters;
        public float damage = 2f;
        [Tooltip("Blessed strikes do this many times the damage.")]
        public float blessedMultiplier = 2f;
        public Blessable blessSource;
        public bool alwaysBlessed;

        [Header("Both")]
        [Tooltip("Metres per second. 0 = any speed.")]
        public float minSpeed;
        public float cooldown = 0.4f;
        public Feedback fx;
        [Tooltip("Strike zones only: played instead of fx when the strike is blessed / unblessed.")]
        public Feedback fxBlessed;
        public Feedback fxUnblessed;

        public UnityEvent onHit = new UnityEvent();
        public UnityEvent onExit = new UnityEvent();

        /// <summary>The GameObject that entered (the VerbKey's object, or the monster).</summary>
        public event Action<GameObject> Hit;
        public event Action<GameObject> Exited;

        float nextTime;
        Vector3 lastPos;
        Vector3 velocity;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void Update()
        {
            if (Time.deltaTime > 0f)
                velocity = Vector3.Lerp(velocity, (transform.position - lastPos) / Time.deltaTime, 0.5f);
            lastPos = transform.position;
        }

        void OnTriggerEnter(Collider other)
        {
            if (Time.time < nextTime) return;

            if (hitMonsters)
            {
                IHittable target = other.GetComponentInParent<IHittable>();
                if (target == null) return;
                if (velocity.magnitude < minSpeed) return;

                bool blessed = alwaysBlessed || (blessSource != null && blessSource.blessed);
                target.TakeHit(blessed ? damage * blessedMultiplier : damage, blessed);

                Feedback.PlayIf(fx);
                Feedback.PlayIf(blessed ? fxBlessed : fxUnblessed);
                nextTime = Time.time + cooldown;
                onHit.Invoke();
                Hit?.Invoke(((Component)target).gameObject);
                return;
            }

            VerbKey k = other.GetComponentInParent<VerbKey>();
            if (k == null) return;
            if (!string.IsNullOrEmpty(requiredKey) && k.key != requiredKey) return;
            if (Mathf.Max(velocity.magnitude, k.Velocity.magnitude) < minSpeed) return;

            Feedback.PlayIf(fx);
            nextTime = Time.time + cooldown;
            onHit.Invoke();
            Hit?.Invoke(k.gameObject);
        }

        void OnTriggerExit(Collider other)
        {
            if (hitMonsters) return;
            VerbKey k = other.GetComponentInParent<VerbKey>();
            if (k == null) return;
            if (!string.IsNullOrEmpty(requiredKey) && k.key != requiredKey) return;
            onExit.Invoke();
            Exited?.Invoke(k.gameObject);
        }

        /// <summary>Tolerance slider: changes a sphere zone's radius.</summary>
        public void SetRadius(float r)
        {
            var s = GetComponent<SphereCollider>();
            if (s != null) s.radius = r;
        }
    }
}
