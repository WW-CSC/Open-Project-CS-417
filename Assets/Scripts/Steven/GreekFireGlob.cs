using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// One burning glob of Greek fire.
    /// Force Dynamics (5 forces, applied every physics step):
    ///   1 Pump thrust   2 Air drag   3 Heat updraft   4 Wind   5 Adhesion (sticking to what it hits)
    /// Force Interconnections (5 quantities feeding them):
    ///   Pressure → thrust strength · Fuel → how long thrust lasts · Heat → updraft and adhesion ·
    ///   Fog density → wind strength and how fast Heat is lost · Distance from the nozzle → drag
    /// The glob's collider must be a trigger.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GreekFireGlob : MonoBehaviour
    {
        public float thrustForce = 2.2f;
        public float dragCoefficient = 0.004f;
        public float buoyancy = 7f;
        public float windStrength = 1.5f;
        public Vector3 windDirection = new Vector3(1f, 0f, 0.4f);
        public float adhesionStrength = 25f;
        public float coolPerSecond = 0.22f;
        public float burnDamagePerSecond = 1.5f;
        public float life = 7f;
        public Renderer look;
        public Light glow;

        [Header("State (read only)")]
        public float heat = 1f;

        Rigidbody rb;
        Vector3 origin;
        Vector3 thrustDir;
        float pressure;
        float thrustTime;
        float age;
        bool stuck;
        FixedJoint joint;
        IHittable burning;
        float burnTimer;
        Vector3 baseScale;

        public void Launch(Transform nozzle, float pressure01, float fuel01)
        {
            rb = GetComponent<Rigidbody>();
            origin = nozzle.position;
            thrustDir = nozzle.forward;
            pressure = pressure01;
            thrustTime = 0.05f + 0.3f * fuel01;                    // Fuel → thrust duration
            rb.linearVelocity = thrustDir * (3f + 9f * pressure01);
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            baseScale = transform.localScale;
        }

        static float Fog => RenderSettings.fog ? RenderSettings.fogDensity : 0f;

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            age += dt;
            heat = Mathf.Max(0f, heat - coolPerSecond * (1f + 15f * Fog) * dt);   // Fog → cooling

            if (!stuck && !rb.isKinematic)
            {
                // 1 Thrust: Pressure sets its strength, Fuel its duration.
                if (age < thrustTime)
                    rb.AddForce(thrustDir * thrustForce * pressure, ForceMode.Force);

                // 2 Drag: the stream breaks up as it travels, so drag grows with distance from the nozzle.
                Vector3 v = rb.linearVelocity;
                float dist = Vector3.Distance(origin, transform.position);
                rb.AddForce(-v * v.magnitude * dragCoefficient * (1f + 0.3f * dist), ForceMode.Force);

                // 3 Updraft: hot globs rise.
                rb.AddForce(Vector3.up * buoyancy * heat * rb.mass, ForceMode.Force);

                // 4 Wind: carried by the fog; thicker fog, stronger push.
                rb.AddForce(windDirection.normalized * windStrength * (0.3f + 25f * Fog) * rb.mass, ForceMode.Force);
            }

            // 5 Adhesion: holds while hot; the hold weakens as Heat drops and the glob falls away.
            if (joint != null) joint.breakForce = adhesionStrength * heat;
            if (stuck && joint == null && rb.isKinematic && heat < 0.15f)
            {
                transform.SetParent(null, true);
                rb.isKinematic = false;
                stuck = false;
            }

            if (burning != null && heat > 0.1f)
            {
                burnTimer += dt;
                if (burnTimer >= 0.5f)
                {
                    burnTimer = 0f;
                    burning.TakeHit(burnDamagePerSecond * 0.5f * heat, false);
                }
            }

            transform.localScale = baseScale * (0.5f + 0.5f * heat);
            if (look != null) look.material.color = Color.Lerp(new Color(0.15f, 0.08f, 0.05f), new Color(1f, 0.55f, 0.1f), heat);
            if (glow != null) glow.intensity = 2f * heat;

            if (age > life || (heat <= 0.02f && !stuck)) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            if (stuck || heat < 0.15f || other.isTrigger) return;
            if (other.GetComponentInParent<GreekFireGlob>() != null) return;
            if (other.GetComponentInParent<GreekFireSiphon>() != null) return;

            stuck = true;
            burning = other.GetComponentInParent<IHittable>();
            Rigidbody body = other.attachedRigidbody;
            if (body != null && !body.isKinematic)
            {
                joint = gameObject.AddComponent<FixedJoint>();
                joint.connectedBody = body;
                joint.breakForce = adhesionStrength * heat;
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
                rb.isKinematic = true;
                transform.SetParent(other.transform, true);
            }
        }

        void OnJointBreak(float force)
        {
            joint = null;
            stuck = false;
            burning = null;
        }
    }
}
