using System.Collections.Generic;
using System.Reflection;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Venatio
{
    /// <summary>
    /// Puts Justin's psalter (Assets/Psalter) on the Father in any scene that has the Blessed Arms Kit.
    ///
    /// At startup it builds what Justin's test scene had by hand, but against this scene's rig: the book on
    /// the left hip (mirror of the pistol holster), the gesture recognizer and the player's Miracle Target.
    /// Justin's private fields are filled before his scripts wake up.
    ///
    /// The book is carried like the pistol (HolsterPin): grip it at the hip with either hand and it comes
    /// off and opens at once. Let go anywhere and it flies back to the hip and closes.
    /// While it is held: trigger of the hand holding it = next page, Y or B of that hand = previous page.
    /// Opening the book on a miracle's pages starts that miracle's gesture by itself: the glowing marker
    /// shows where the free hand goes. Y or B of the free hand dismisses it until the page is turned.
    ///
    /// The Shield miracle glows gold, blocks hits on the player (see PlayerHealthBridge) and has
    /// slots for a voice line when it is raised, a sound per blocked blow and a line when it breaks.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class PsalterBridge : MonoBehaviour
    {
        public static PsalterBridge Instance { get; private set; }

        [Header("Justin's psalter")]
        [Tooltip("Assets/Psalter/PsalterPrefab.")]
        public Psalter psalterPrefab;
        [Tooltip("Pages added at start, in order (the six in Assets/Psalter/Miracles).")]
        public BaseMiracleDefinition[] miracles;
        [Tooltip("Assets/Psalter/GestureSystem/GestureCheckpointMarker.")]
        public GameObject gestureCheckpointPrefab;
        [Tooltip("0.3 = a pocket psalter, about 15 x 22 cm closed. Justin's test scene used 0.5.")]
        public float bookScale = 0.3f;

        [Header("Holster")]
        [Tooltip("An empty under the kit's Body on the left hip, the mirror of Holster R Pistol. The book's spine sits here.")]
        public Transform holster;
        [Tooltip("Let go this close to the hip and it counts as putting the book away.")]
        public float holsterRadius = 0.3f;
        [Tooltip("How far the open pages tilt back toward the face when held (degrees).")]
        public float readingTilt = 35f;

        [Header("Speed (Justin's test scene used 1 second for each)")]
        public float openTime = 0.3f;
        public float closeTime = 0.25f;
        public float pageTime = 0.25f;

        [Header("Buttons while the book is held (per hand)")]
        public InputAction leftTrigger = new InputAction("Psalter L Trigger", InputActionType.Button, "<XRController>{LeftHand}/{TriggerButton}");
        public InputAction rightTrigger = new InputAction("Psalter R Trigger", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
        public InputAction leftUpper = new InputAction("Psalter Y", InputActionType.Button, "<XRController>{LeftHand}/{SecondaryButton}");
        public InputAction rightUpper = new InputAction("Psalter B", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");

        [Header("Gesture markers")]
        [Tooltip("Size of the dot at the centre of the marker (metres). Justin's marker was a 20 cm grey ball.")]
        public float markerSize = 0.03f;
        [Tooltip("How strongly the dot shows. Low = barely there.")]
        [Range(0f, 1f)] public float markerStrength = 0.35f;
        [Tooltip("Width of the soft glow around the dot (metres).")]
        public float glowSize = 0.14f;
        [Tooltip("How bright the glow is. Kept dim on purpose.")]
        [Range(0f, 1f)] public float glowStrength = 0.22f;
        [Tooltip("A faint gold light that falls on the hand as it reaches the marker. 0 = none.")]
        public float glowLight = 0.35f;
        [Tooltip("Seconds after a gesture ends (cast, timed out) before the open page offers it again.")]
        public float rearmDelay = 1.2f;

        [Header("Shield miracle")]
        [Tooltip("Metres between the back of the book and the nearest part of the shield, on the side away from the face.")]
        public float shieldGap = 0.03f;
        [Tooltip("The shield's longest side, in metres. A crusader's heater shield is about 0.8 m; Justin's model came in at 1.8 m.")]
        public float shieldSize = 0.9f;
        public Color shieldGold = new Color(1f, 0.78f, 0.3f);
        [Tooltip("Emission strength on the shield's materials.")]
        public float shieldGlow = 2.2f;
        [Tooltip("A small gold light inside the shield. 0 = none.")]
        public float shieldLight = 1.5f;
        public float shieldLightRange = 2.5f;
        [Tooltip("Spoken when the shield is raised (the slot for the voice line).")]
        public AudioClip shieldVoiceLine;
        [Tooltip("Played each time it stops a blow.")]
        public AudioClip shieldBlockSound;
        [Tooltip("Spoken or played when the last charge is spent.")]
        public AudioClip shieldBreakLine;
        [Range(0f, 1f)] public float voiceVolume = 1f;
        public UnityEvent onShieldRaised = new UnityEvent();
        public UnityEvent onShieldBlocked = new UnityEvent();
        public UnityEvent onShieldBroken = new UnityEvent();

        [Header("Other sounds (optional)")]
        public Feedback fxOpen;
        public Feedback fxPage;

        public Psalter Book { get; private set; }
        public HolsterPin Pin { get; private set; }
        public bool IsDrawn => grab != null && grab.isSelected;
        public bool IsOpen => Book != null && Book.isOpen;

        XROrigin origin;
        Transform leftHand, rightHand;
        XRBaseInteractor[] leftInteractors = new XRBaseInteractor[0];
        XRBaseInteractor[] rightInteractors = new XRBaseInteractor[0];
        XRGrabInteractable grab;
        TraceRecognizer recognizer;
        CharacterController capsule;
        AudioSource voice;

        ShieldMiracleEffect shield;
        Light shieldLamp;
        readonly List<Material> shieldMats = new List<Material>();
        float flash;

        // ---------------- setup ----------------

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in shieldMats) if (m != null) Destroy(m);
        }

        void Start()
        {
            origin = FindAnyObjectByType<XROrigin>();
            if (psalterPrefab == null || origin == null || origin.Camera == null)
            {
                Debug.LogWarning("PsalterBridge: needs the Psalter prefab and an XR Origin in the scene.", this);
                enabled = false;
                return;
            }
            capsule = origin.GetComponent<CharacterController>();
            FindHands();
            if (leftHand == null) { Debug.LogWarning("PsalterBridge: no left hand found.", this); enabled = false; return; }
            if (holster == null) holster = MakeHolster();

            var playerTarget = MakePlayerTarget();
            recognizer = MakeRecognizer();
            Book = MakeBook(playerTarget, recognizer);
            if (Book == null || !MakeCarry()) { enabled = false; return; }

            leftTrigger.performed += _ => OnTrigger(true);
            rightTrigger.performed += _ => OnTrigger(false);
            leftUpper.performed += _ => OnUpper(true);
            rightUpper.performed += _ => OnUpper(false);
        }

        void OnEnable()
        {
            leftTrigger.Enable(); rightTrigger.Enable(); leftUpper.Enable(); rightUpper.Enable();
        }

        void OnDisable()
        {
            leftTrigger.Disable(); rightTrigger.Disable(); leftUpper.Disable(); rightUpper.Disable();
        }

        void FindHands()
        {
            var ft = FindAnyObjectByType<Fingertip>();
            if (ft != null) leftHand = ft.hand;
            foreach (var t in origin.GetComponentsInChildren<Transform>(true))
            {
                if (leftHand == null && (t.name == "Left Controller" || t.name == "Left Hand")) leftHand = t;
                if (rightHand == null && (t.name == "Right Controller" || t.name == "Right Hand")) rightHand = t;
            }
            if (leftHand != null) leftInteractors = leftHand.GetComponentsInChildren<XRBaseInteractor>(true);
            if (rightHand != null) rightInteractors = rightHand.GetComponentsInChildren<XRBaseInteractor>(true);
        }

        Transform MakeHolster()
        {
            // No holster in the kit: hang it off the Body anchor, or the camera's floor point as a last resort.
            var body = FindAnyObjectByType<BodyAnchor>();
            var h = new GameObject("Holster L Psalter").transform;
            h.SetParent(body != null ? body.transform : origin.transform, false);
            h.localPosition = body != null ? new Vector3(-0.15f, -0.08f, 0.04f) : new Vector3(-0.15f, 0.95f, 0.04f);
            h.localRotation = new Quaternion(-0.5f, 0.5f, 0.5f, 0.5f);
            return h;
        }

        MiracleTarget MakePlayerTarget()
        {
            var go = origin.gameObject;
            if (go.GetComponent<PlayerMiracleReceiver>() == null) go.AddComponent<PlayerMiracleReceiver>();   // adds the MiracleTarget too
            return go.GetComponent<MiracleTarget>();
        }

        TraceRecognizer MakeRecognizer()
        {
            var go = new GameObject("Psalter Gestures");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var vis = go.AddComponent<GestureVisualizer>();
            SetField(vis, "checkpointPrefab", MakeMarker());
            var rec = go.AddComponent<TraceRecognizer>();
            SetField(rec, "rigRoot", origin.transform);
            SetField(rec, "head", origin.Camera.transform);
            SetField(rec, "leftHand", leftHand);
            SetField(rec, "rightHand", rightHand);
            SetField(rec, "visualizer", vis);
            go.SetActive(true);
            return rec;
        }

        // A small, faint gold dot instead of Justin's grey ball, with no collider (his ball was solid,
        // so a bullet or a thrown charger could hit it). Kept inactive; the visualizer copies it.
        GameObject MakeMarker()
        {
            var template = new GameObject("Gesture Marker (template)");
            template.SetActive(false);
            template.transform.SetParent(transform, false);
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dot.GetComponent<Collider>());
            dot.name = "Dot";
            dot.transform.SetParent(template.transform, false);
            dot.transform.localScale = Vector3.one * markerSize;
            var r = dot.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh != null)
            {
                var m = new Material(sh) { name = "Gesture Marker (generated)" };
                Color c = shieldGold; c.a = markerStrength;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                // See-through, so it reads as a faint glow (if the build strips this, it is a small solid dot).
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                r.sharedMaterial = m;
            }
            MakeGlow(template.transform);
            return template;
        }

        // A soft gold halo around the dot: one camera-facing particle that never dies, drawn additively
        // with a round falloff, so it reads as a glow rather than a ball. Plus a faint light for the hand.
        void MakeGlow(Transform parent)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = glowSize;
            Color c = shieldGold; c.a = glowStrength;
            main.startColor = c;
            main.maxParticles = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = ps.shape;
            shape.enabled = false;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sharedMaterial = GlowMaterial();

            if (glowLight > 0f)
            {
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = shieldGold;
                l.range = 0.3f;
                l.intensity = glowLight;
                l.shadows = LightShadows.None;
            }
        }

        static Material glowMat;

        static Material GlowMaterial()
        {
            if (glowMat != null) return glowMat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            var m = new Material(sh) { name = "Gesture Glow (generated)" };
            // Round falloff: bright middle, nothing at the edge.
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Gesture Glow" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)(255f * d * d);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);   // additive
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 5;
            glowMat = m;
            return m;
        }

        Psalter MakeBook(MiracleTarget playerTarget, TraceRecognizer rec)
        {
            // Build it under an inactive parent so Justin's Awake sees the fields filled in.
            var holder = new GameObject("Psalter (setting up)");
            holder.SetActive(false);
            var book = Instantiate(psalterPrefab, holder.transform);
            book.name = "Psalter";
            book.transform.localScale = Vector3.one * bookScale;

            var list = miracles != null && miracles.Length > 0 ? miracles : new BaseMiracleDefinition[0];
            SetField(book, "testMiracles", list);
            var castOrigin = book.transform.Find("CastOrigin");
            SetField(book, "castOrigin", castOrigin != null ? castOrigin : book.transform);
            SetField(book, "playerEffectOrigin", origin.transform);
            SetField(book, "playerTarget", playerTarget);
            SetField(book, "traceRecognizer", rec);

            // Our buttons drive the book. With these empty, Justin's own bindings stay off,
            // and there is no open/close button: it opens when drawn and closes when put away.
            book.openAction = null;
            book.closeAction = null;
            book.nextPageAction = null;
            book.previousPageAction = null;
            book.castAction = null;
            book.cancelAction = null;
            book.openAnimDuration = openTime;
            book.closeAnimDuration = closeTime;
            book.nextPageAnimDuration = pageTime;
            book.previousPageAnimDuration = pageTime;

            book.transform.SetParent(holster, false);
            Destroy(holder);   // the book is no longer under it; this also wakes the book up

            if (capsule != null)
                foreach (var c in book.GetComponentsInChildren<Collider>(true))
                    if (c != null) Physics.IgnoreCollision(c, capsule);
            return book;
        }

        bool MakeCarry()
        {
            grab = Book.GetComponent<XRGrabInteractable>();
            if (grab == null) { Debug.LogWarning("PsalterBridge: the psalter prefab has no XR Grab Interactable.", this); return false; }

            // Justin's prefab measures 0.5 x 0.75 (x 0.1 thick) before scaling; the spine is at x = 0.
            float halfWidth = 0.275f * bookScale, halfHeight = 0.375f * bookScale;

            // The hip seat: the middle of the closed book sits on the holster point.
            var seat = new GameObject("Psalter Seat").transform;
            seat.SetParent(holster, false);
            seat.localPosition = new Vector3(-halfWidth, 0f, 0f);

            // Held by the bottom of the spine, pages tilted back toward the face, book reaching forward.
            var grip = new GameObject("Psalter Grip").transform;
            grip.SetParent(Book.transform, false);
            grip.localPosition = new Vector3(0f, 0f, -(halfHeight + 0.02f) / bookScale);
            grip.localRotation = Quaternion.Euler(readingTilt, 0f, 0f);
            grab.attachTransform = grip;
            grab.throwOnDetach = false;
            // Justin's prefab sits on interaction layer 1, but the starter rig's hands only reach
            // "Default" (layer 0). That is why the book could not be gripped at all.
            grab.interactionLayers = 1;

            Pin = Book.gameObject.AddComponent<HolsterPin>();
            Pin.holster = seat;
            Pin.startHolstered = true;
            Pin.mustBeEquippedFirst = false;
            Pin.equipRadius = holsterRadius;

            grab.selectEntered.AddListener(OnDrawn);
            grab.selectExited.AddListener(OnPutAway);
            Book.SetEquipped(false);   // closed and asleep at the hip
            return true;
        }

        void OnDrawn(SelectEnterEventArgs a)
        {
            if (Book.isOpen) return;
            Book.SetEquipped(true);
            Book.Open(openTime, () => { });
            Feedback.PlayIf(fxOpen);
        }

        void OnPutAway(SelectExitEventArgs a)
        {
            if (grab.isSelected) return;   // still in the other hand
            Book.Close(closeTime, () => { if (!grab.isSelected) Book.SetEquipped(false); });
        }

        static void SetField(object target, string field, object value)
        {
            var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null) { Debug.LogWarning("PsalterBridge: " + target.GetType().Name + " has no field '" + field + "' any more. Justin may have renamed it."); return; }
            f.SetValue(target, value);
        }

        // ---------------- every frame ----------------

        void Update()
        {
            if (Book == null) return;
            AutoArm();
            UpdateShield();
        }

        float nextArm;
        bool wasRecognizing;
        BaseMiracleDefinition dismissed;

        // No button: whenever the open book shows a miracle's pages, its gesture is waiting.
        void AutoArm()
        {
            if (recognizer == null) return;
            bool busy = recognizer.IsRecognizing;
            if (wasRecognizing && !busy) nextArm = Time.time + rearmDelay;   // just cast, timed out or cancelled
            wasRecognizing = busy;

            var current = IsDrawn && Book.isOpen ? Book.GetCurrentMiracle() : null;
            if (current != dismissed) dismissed = null;   // turning the page lifts a dismissal

            // The gesture is laid out around where the head was when it started. If he has walked or turned
            // since, and not begun the gesture yet, lay it out again where he is now.
            Transform head = origin.Camera.transform;
            if (busy && recognizer.CurrentCheckpoint == 0 &&
                (Vector3.Distance(head.position, armPos) > 0.3f || Mathf.Abs(Mathf.DeltaAngle(head.eulerAngles.y, armYaw)) > 25f))
            {
                recognizer.Cancel();
                busy = wasRecognizing = false;
                nextArm = 0f;
            }

            // This page's miracle is already working (the shield is up): no markers until it ends.
            if (current != null && IsRunning(current))
            {
                if (busy && recognizer.CurrentCheckpoint == 0) { recognizer.Cancel(); wasRecognizing = false; }
                return;
            }

            if (busy || current == null || current == dismissed || Time.time < nextArm) return;
            if (Book.TryCastCurrentMiracle())
            {
                wasRecognizing = true;
                armPos = head.position;
                armYaw = head.eulerAngles.y;
            }
        }

        Vector3 armPos;
        float armYaw;

        bool IsRunning(BaseMiracleDefinition m)
        {
            var active = Book.ActiveEffect;
            if (active == null || m.effect == null) return false;
            return active.definition == m.effect.definition || active.GetType() == m.effect.GetType();
        }

        bool HeldIn(bool left)
        {
            if (!IsDrawn) return false;
            var by = grab.firstInteractorSelecting as Component;
            var hand = left ? leftHand : rightHand;
            return by != null && hand != null && by.transform.IsChildOf(hand);
        }

        bool HandBusy(bool left)
        {
            foreach (var i in left ? leftInteractors : rightInteractors) if (i != null && i.hasSelection) return true;
            return false;
        }

        void OnTrigger(bool left)
        {
            if (!IsDrawn) return;
            if (HeldIn(left))
            {
                if (Book.isOpen) Book.NextPage(pageTime, () => Feedback.PlayIf(fxPage));
            }
            // The free hand's trigger does nothing here any more: the gesture starts by itself.
        }

        void OnUpper(bool left)
        {
            if (!IsDrawn) return;
            if (HeldIn(left))
            {
                if (Book.isOpen) Book.PreviousPage(pageTime, () => Feedback.PlayIf(fxPage));
            }
            else if (!HandBusy(left) && recognizer != null && recognizer.IsRecognizing)
            {
                dismissed = Book.GetCurrentMiracle();   // stays away until the page is turned
                recognizer.Cancel();   // Justin's psalter drops the pending miracle
            }
        }

        // ---------------- shield ----------------

        /// <summary>
        /// Called by PlayerHealthBridge when the player is about to lose health.
        /// True = the raised shield took the blow.
        /// </summary>
        public static bool TryBlockHit()
        {
            if (Instance == null) return false;
            var s = Instance.CurrentShield();
            if (s == null) return false;
            bool last = s.RemainingBlows <= 1;
            if (!s.TryBlockHit()) return false;
            Instance.Blocked(last);
            return true;
        }

        public static bool ShieldUp => Instance != null && Instance.CurrentShield() != null;

        ShieldMiracleEffect CurrentShield()
        {
            if (Book == null) return null;
            var s = Book.ActiveEffect as ShieldMiracleEffect;
            return s != null && s.IsRunning ? s : null;
        }

        void UpdateShield()
        {
            var s = CurrentShield();
            if (s != shield)
            {
                if (s != null) Raised(s);
                shield = s;
            }
            if (shield == null) return;

            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
            float breathe = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);
            Color e = shieldGold * (shieldGlow * breathe + flash * 4f);
            foreach (var m in shieldMats) if (m != null && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
            if (shieldLamp != null) shieldLamp.intensity = shieldLight * (breathe + flash * 2f);
        }

        void Raised(ShieldMiracleEffect s)
        {
            SeatShield(s);

            shieldMats.Clear();
            foreach (var r in s.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials;   // instances, destroyed with the shield
                foreach (var m in mats)
                {
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(m.GetColor("_BaseColor"), shieldGold, 0.6f));
                    else if (m.HasProperty("_Color")) m.color = Color.Lerp(m.color, shieldGold, 0.6f);
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                        m.SetColor("_EmissionColor", shieldGold * shieldGlow);
                    }
                    shieldMats.Add(m);
                }
            }
            if (shieldLight > 0f)
            {
                var lgo = new GameObject("Shield Glow");
                lgo.transform.SetParent(s.transform, false);
                shieldLamp = lgo.AddComponent<Light>();
                shieldLamp.type = LightType.Point;
                shieldLamp.color = shieldGold;
                shieldLamp.range = shieldLightRange;
                shieldLamp.intensity = shieldLight;
                shieldLamp.shadows = LightShadows.None;
            }
            flash = 1f;
            Say(shieldVoiceLine);
            onShieldRaised.Invoke();
        }

        // Justin's cast point is 1.5 book-lengths out (0.45 m at this size). Bring the shield in so its
        // middle lines up with the middle of the open book and its nearest edge is Shield Gap behind the
        // back cover (the side away from the reader). It is parented under the book, so it stays there.
        void SeatShield(ShieldMiracleEffect s)
        {
            Transform book = Book.transform;
            s.transform.position = book.position - book.up * shieldGap;

            // Its colliders become triggers: a solid 1.8 m slab held at the player's legs was something the
            // capsule could step onto and ride up (the shield carrying the player into the sky). Blocking is
            // done by its charges (TryBlockHit), not by its collider, so nothing is lost.
            foreach (var c in s.GetComponentsInChildren<Collider>(true)) c.isTrigger = true;

            // Size it like a shield a man can carry.
            float longest = Longest(s);
            if (longest > 0.0001f && shieldSize > 0f) s.transform.localScale *= shieldSize / longest;

            // Measure the shield's mesh in the book's own axes (book units; x/z = across the pages, y = through them).
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            bool any = false;
            foreach (var mf in s.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = book.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    any = true;
                }
            }
            if (!any) return;

            const float backCover = -0.05f;   // underside of Justin's back cover, in book units
            float gap = shieldGap / Mathf.Max(0.01f, bookScale);
            Vector3 centre = (min + max) * 0.5f;
            Vector3 shift = new Vector3(-centre.x, backCover - gap - max.y, -centre.z);
            s.transform.position += book.TransformVector(shift);
        }

        static float Longest(ShieldMiracleEffect s)
        {
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            bool any = false;
            foreach (var mf in s.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = s.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p); any = true;
                }
            }
            if (!any) return 0f;
            Vector3 size = Vector3.Scale(max - min, s.transform.lossyScale);
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        }

        /// <summary>True for the book, its pages and the shield: things the player carries and must never stand on.</summary>
        public static bool IsCarried(Collider c)
        {
            return Instance != null && Instance.Book != null && c != null && c.transform.IsChildOf(Instance.Book.transform);
        }

        void Blocked(bool last)
        {
            flash = 1f;
            Say(shieldBlockSound);
            Fingertip.Pulse(0.6f, 0.12f);
            onShieldBlocked.Invoke();
            if (last)
            {
                Say(shieldBreakLine);
                onShieldBroken.Invoke();
            }
        }

        void Say(AudioClip clip)
        {
            if (clip != null) voice.PlayOneShot(clip, voiceVolume);
        }
    }
}
