using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// The Greek-fire siphon from the parish church. A/X pumps it (Pressure); holding the trigger
    /// sprays burning globs while there is Pressure and Fuel. Each glob is moved by five forces
    /// (see GreekFireGlob); Pressure and Fuel are two of the five quantities they depend on.
    /// </summary>
    public class GreekFireSiphon : MonoBehaviour
    {
        public XRGrabInteractable grab;
        public PropVerb trigger;
        public PropVerb pump;
        public Transform nozzle;
        public Rigidbody globPrefab;

        [Range(0f, 1f)] public float pressure = 0f;
        [Range(0f, 1f)] public float fuel = 1f;
        public float pressurePerPump = 0.2f;
        public float pressureLossPerSecond = 0.18f;
        public float fuelPerGlob = 0.004f;
        public float globsPerSecond = 24f;

        public Feedback fxPump;
        public Feedback fxSpray;
        public EasePunch pumpEase;
        [Tooltip("Optional: scales with Pressure, like a gauge.")]
        public Transform pressureGauge;

        bool spraying;
        float acc;
        Collider[] own;
        Vector3 gaugeScale;

        void Awake()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            own = GetComponentsInChildren<Collider>(true);
            if (pressureGauge != null) gaugeScale = pressureGauge.localScale;
        }

        void OnEnable()
        {
            if (trigger != null) { trigger.Used += StartSpray; trigger.Released += StopSpray; }
            if (pump != null) pump.Used += Pump;
        }

        void OnDisable()
        {
            if (trigger != null) { trigger.Used -= StartSpray; trigger.Released -= StopSpray; }
            if (pump != null) pump.Used -= Pump;
        }

        void StartSpray()
        {
            spraying = true;
            if (pressure > 0.05f && fuel > 0f) Feedback.PlayIf(fxSpray);
        }

        void StopSpray() { spraying = false; }

        public void Pump()
        {
            pressure = Mathf.Clamp01(pressure + pressurePerPump);
            Feedback.PlayIf(fxPump);
            if (pumpEase != null) pumpEase.Play();
        }

        void Update()
        {
            if (pressureGauge != null)
                pressureGauge.localScale = new Vector3(gaugeScale.x, gaugeScale.y * Mathf.Max(0.05f, pressure), gaugeScale.z);

            if (grab != null && !grab.isSelected) spraying = false;
            if (!spraying || fuel <= 0f || pressure <= 0.02f) return;

            acc += Time.deltaTime * globsPerSecond;
            while (acc >= 1f)
            {
                acc -= 1f;
                Spawn();
            }
            pressure = Mathf.Max(0f, pressure - pressureLossPerSecond * Time.deltaTime);
        }

        void Spawn()
        {
            if (globPrefab == null || nozzle == null) return;
            Rigidbody g = Instantiate(globPrefab, nozzle.position, nozzle.rotation);
            var gc = g.GetComponent<Collider>();
            if (gc != null) foreach (var c in own) if (c != null) Physics.IgnoreCollision(gc, c);
            var glob = g.GetComponent<GreekFireGlob>();
            if (glob != null) glob.Launch(nozzle, pressure, fuel);
            fuel = Mathf.Max(0f, fuel - fuelPerGlob);
        }
    }
}
