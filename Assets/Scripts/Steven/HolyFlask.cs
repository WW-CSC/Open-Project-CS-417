using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// The holy-water flask. Trigger (while held) pulls or pushes the cork; the cork hangs from its
    /// tether when out. Tipped while uncorked, it pours drops that bless the morning star and burn
    /// Husks and Stregas. Every few drops spend one Holy Water.
    /// </summary>
    public class HolyFlask : MonoBehaviour
    {
        public PropVerb uncorkVerb;
        public TiltVerb pourVerb;
        public Transform mouth;
        public Rigidbody dropPrefab;
        public Rigidbody cork;
        public Transform corkHome;

        public Feedback fxUncork;
        public Feedback fxPour;

        public float dropsPerSecond = 9f;
        public int dropsPerHolyWater = 8;

        public bool Corked { get; private set; } = true;

        ResourceManager rm;
        float acc;
        int dropCount;
        Collider[] own;

        void Awake() { own = GetComponentsInChildren<Collider>(true); }

        void OnEnable()
        {
            if (uncorkVerb != null) uncorkVerb.Used += ToggleCork;
            if (pourVerb != null) pourVerb.Tilted += OnStartPour;
        }

        void OnDisable()
        {
            if (uncorkVerb != null) uncorkVerb.Used -= ToggleCork;
            if (pourVerb != null) pourVerb.Tilted -= OnStartPour;
        }

        void Start()
        {
            rm = ResourceManager.Find();
            SetCork(true);
        }

        public void ToggleCork()
        {
            SetCork(!Corked);
            Feedback.PlayIf(fxUncork);
        }

        void SetCork(bool corked)
        {
            Corked = corked;
            if (cork == null) return;
            cork.isKinematic = corked;
            if (corked && corkHome != null)
            {
                cork.transform.position = corkHome.position;
                cork.transform.rotation = corkHome.rotation;
            }
            else if (!corked && mouth != null)
            {
                cork.AddForce(mouth.up * 0.4f + mouth.right * 0.2f, ForceMode.Impulse);
            }
        }

        void OnStartPour()
        {
            if (!Corked && rm != null && rm.Get(Res.HolyWater) > 0) Feedback.PlayIf(fxPour);
        }

        void Update()
        {
            if (Corked && cork != null && corkHome != null)
            {
                cork.transform.position = corkHome.position;
                cork.transform.rotation = corkHome.rotation;
            }

            if (Corked || pourVerb == null || !pourVerb.IsTilted || rm == null) return;
            if (rm.Get(Res.HolyWater) <= 0) return;

            acc += Time.deltaTime * dropsPerSecond;
            while (acc >= 1f)
            {
                acc -= 1f;
                SpawnDrop();
                dropCount++;
                if (dropCount >= dropsPerHolyWater)
                {
                    dropCount = 0;
                    rm.TrySpend(Res.HolyWater, 1);
                }
            }
        }

        void SpawnDrop()
        {
            if (dropPrefab == null || mouth == null) return;
            Rigidbody d = Instantiate(dropPrefab, mouth.position, Quaternion.identity);
            d.linearVelocity = mouth.up * 1.2f + Random.insideUnitSphere * 0.15f;
            var dc = d.GetComponent<Collider>();
            if (dc != null) foreach (var c in own) if (c != null) Physics.IgnoreCollision(dc, c);
        }
    }
}
