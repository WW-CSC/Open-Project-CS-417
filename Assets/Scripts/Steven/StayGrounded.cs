using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Keeps the Father's feet on the ground, whatever he bumps into.
    ///
    /// The XR rig's own Gravity Provider counts anything on the Default layer under the feet as
    /// ground, and its capsule can step up 0.5 m. So a monster, the psalter's shield or a prop held low
    /// could be stepped onto, and then carry him up and hold him there: gravity never kicked in
    /// because he was "standing" on it.
    ///
    /// Every frame this looks for the real ground under his feet: the world, not monsters, not anything
    /// held in a hand, not the psalter or its shield, not loose physics props.
    ///  - Standing on one of those: the capsule stops colliding with it and he drops to the real ground.
    ///  - Hanging in the air for a moment without coming down: he falls, with his own gravity.
    /// It also lowers the capsule's step height to something a person can actually step up.
    ///
    /// KitLinker puts this on the XR Origin and tells it about every Mob it finds.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class StayGrounded : MonoBehaviour
    {
        public float gravity = 9.81f;
        public float maxFallSpeed = 20f;
        [Tooltip("Ground further below the feet than this counts as standing on air.")]
        public float skin = 0.06f;
        [Tooltip("Highest step the capsule may climb on its own. The starter rig uses 0.5 m, enough to climb onto a monster.")]
        public float maxStep = 0.3f;
        [Tooltip("Hanging in the air this long without moving up or down = the rig is not pulling him down, so this does.")]
        public float stuckTime = 0.4f;

        CharacterController cc;
        float fall, stillInAir, lastY;
        bool takingOver;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cc.stepOffset > maxStep) cc.stepOffset = maxStep;
            lastY = transform.position.y;
        }

        /// <summary>Stop the capsule from colliding with this monster's solid colliders.</summary>
        public void Ignore(Mob mob)
        {
            if (mob == null || cc == null) return;
            foreach (var c in mob.GetComponentsInChildren<Collider>(true))
                if (c != null && !c.isTrigger) Physics.IgnoreCollision(cc, c, true);
        }

        /// <summary>Things that are never ground: monsters, carried things, loose props.</summary>
        static bool NotGround(Collider col)
        {
            if (col.GetComponentInParent<Mob>() != null) return true;
            if (PsalterBridge.IsCarried(col)) return true;
            var rb = col.attachedRigidbody;
            if (rb != null)
            {
                if (!rb.isKinematic) return true;   // a loose prop
                var grab = rb.GetComponent<XRGrabInteractable>();
                if (grab != null && grab.isSelected) return true;   // something in a hand
            }
            return col.GetComponentInParent<BodyAnchor>() != null;   // the belt, holsters, bandolier
        }

        void LateUpdate()
        {
            if (cc == null || !cc.enabled || Time.deltaTime <= 0f) return;

            Vector3 feet = transform.TransformPoint(cc.center) + Vector3.down * (cc.height * 0.5f - cc.radius);
            float footY = feet.y - cc.radius;
            int n = Physics.SphereCastNonAlloc(feet + Vector3.up * 0.05f, cc.radius * 0.9f, Vector3.down, hits, 50f, ~0, QueryTriggerInteraction.Ignore);

            float ground = float.NegativeInfinity;
            bool onFake = false;
            for (int i = 0; i < n; i++)
            {
                var col = hits[i].collider;
                if (col == null || col == cc || col.transform.IsChildOf(transform)) continue;
                bool touching = hits[i].distance < 0.15f + skin;
                if (NotGround(col))
                {
                    if (touching)
                    {
                        onFake = true;
                        Physics.IgnoreCollision(cc, col, true);   // let him drop through it
                    }
                    continue;
                }
                // A hit that starts inside a collider has no usable point; it means he is right on it.
                float y = hits[i].distance <= 0f ? footY : hits[i].point.y;
                if (y > ground) ground = y;
            }

            float gap = float.IsNegativeInfinity(ground) ? float.PositiveInfinity : footY - ground;
            float y0 = transform.position.y;
            bool moving = Mathf.Abs(y0 - lastY) > 0.0005f;
            lastY = y0;

            if (gap <= skin) { fall = 0f; stillInAir = 0f; takingOver = false; return; }

            // Ordinary falls and jumps (he is moving up or down) are the rig's Gravity Provider's job.
            // Take over only when he is up on something that is not ground, or hanging still in the air.
            stillInAir = moving ? 0f : stillInAir + Time.deltaTime;
            if (onFake || stillInAir >= stuckTime) takingOver = true;
            if (!takingOver) { fall = 0f; return; }

            fall = Mathf.Min(maxFallSpeed, fall + gravity * Time.deltaTime);
            float drop = Mathf.Min(fall * Time.deltaTime, gap);
            if (drop > 0f) cc.Move(Vector3.down * drop);
        }
    }
}
