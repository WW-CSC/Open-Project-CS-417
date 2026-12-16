using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Makes a grabbable into something to throw at monsters. A hit knocks the monster back a little
    /// and halts it for a moment, but does no damage. Spent chargers get this automatically;
    /// it can go on any prop with a Rigidbody and an XR Grab Interactable.
    ///
    /// It also makes sure the object really flies when let go: things that rode in a holster were
    /// grabbed while kinematic, and XRI would otherwise freeze them in the air on release.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ThrowImpact : MonoBehaviour
    {
        [Tooltip("Slower hits than this (m/s) do nothing: a dropped charger should not stagger anyone.")]
        public float minSpeed = 2.5f;
        [Tooltip("Metres of push per kg·m/s of momentum. A 0.25 kg charger thrown at 8 m/s pushes about 0.24 m.")]
        public float pushPerMomentum = 0.12f;
        public float minPush = 0.05f;
        public float maxPush = 0.45f;
        [Tooltip("Seconds the monster stands halted after the hit.")]
        public float stagger = 0.8f;
        [Tooltip("A hit only counts this long after the throw.")]
        public float flightTime = 3f;
        public Feedback fxThud;

        Rigidbody rb;
        XRGrabInteractable grab;
        Vector3 prevPos, heldVelocity, lastVelocity;
        Quaternion prevRot;
        Vector3 heldSpin;
        float armedUntil;
        readonly HashSet<GameObject> hitThisThrow = new HashSet<GameObject>();

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            prevPos = transform.position;
            prevRot = transform.rotation;
        }

        void OnEnable()
        {
            if (grab == null) return;
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }

        void OnDisable()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrab);
            grab.selectExited.RemoveListener(OnRelease);
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            armedUntil = 0f;
            heldVelocity = Vector3.zero;
            heldSpin = Vector3.zero;
            prevPos = transform.position;
            prevRot = transform.rotation;
        }

        void OnRelease(SelectExitEventArgs a)
        {
            if (grab.isSelected) return;   // still in the other hand
            rb.isKinematic = false;
            rb.useGravity = true;
            if (heldVelocity.sqrMagnitude > rb.linearVelocity.sqrMagnitude)
            {
                rb.linearVelocity = heldVelocity;
                rb.angularVelocity = heldSpin;
            }
            armedUntil = Time.time + flightTime;
            hitThisThrow.Clear();
        }

        void Update()
        {
            // While held, follow the hand's speed (smoothed) so the release has a real throw in it.
            if (grab != null && grab.isSelected && Time.deltaTime > 0f)
            {
                Vector3 v = (transform.position - prevPos) / Time.deltaTime;
                heldVelocity = Vector3.Lerp(heldVelocity, v, 0.5f);
                Quaternion d = transform.rotation * Quaternion.Inverse(prevRot);
                d.ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180f) angle -= 360f;
                if (!float.IsNaN(axis.x)) heldSpin = Vector3.Lerp(heldSpin, axis * (angle * Mathf.Deg2Rad / Time.deltaTime), 0.5f);
            }
            prevPos = transform.position;
            prevRot = transform.rotation;
        }

        void FixedUpdate()
        {
            if (!rb.isKinematic) lastVelocity = rb.linearVelocity;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time > armedUntil) return;
            float speed = c.relativeVelocity.magnitude;
            if (speed < minSpeed) return;

            var mob = c.collider.GetComponentInParent<Mob>();
            GameObject who = mob != null ? mob.gameObject : null;
            if (who == null) return;
            if (!hitThisThrow.Add(who)) return;

            Vector3 dir = lastVelocity.sqrMagnitude > 0.01f ? lastVelocity : -c.relativeVelocity;
            float push = Mathf.Clamp(rb.mass * speed * pushPerMomentum, minPush, maxPush);
            if (Knockback.Push(who, dir, push, stagger))
            {
                Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
                if (fxThud != null) fxThud.PlayAt(point);
            }
        }
    }
}
