using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Venatio
{
    /// <summary>
    /// The Kalthoff-system repeating flintlock. Firing cycle:
    ///   raise the muzzle (a ball rolls to the gate) → stroke the lever (ball and powder in, pan primed)
    ///   → pull the trigger.
    /// Reload: open the butt-plate lid, seat the charger's spout in the butt and tip it (powder);
    ///   open the fore-magazine cap and seat the ball tube against it (balls). Both done = 10 rounds.
    /// Every mistake has its own physical answer (see the err* fields).
    /// </summary>
    public class KalthoffPistol : MonoBehaviour
    {
        [Header("Parts")]
        public XRGrabInteractable grab;
        public Transform muzzle;
        public Rigidbody ballPrefab;
        public float muzzleSpeed = 45f;

        [Header("Verbs")]
        public TiltVerb muzzleRaise;
        public TiltVerb lever;
        public TiltVerb frizzen;
        public TiltVerb foreCap;
        public TiltVerb buttLid;
        public PropVerb trigger;
        public PropVerb halfCockButton;
        [Tooltip("Optional: B/Y also strokes the lever, for the simulator and for players who cannot flick.")]
        public PropVerb leverButton;
        public HitboxVerb buttZone;
        public HitboxVerb foreZone;
        public XRSocketInteractor bayonetSocket;

        [Header("Recipes")]
        public CraftStation reloadPlain;
        public CraftStation reloadBlessed;

        [Header("Multimodal")]
        public SmokeTracker smoke;
        public EasePunch recoil;
        public EasePunch leverSnap;
        public Animator shakeAnimator;
        public string shakeTrigger = "Shake";

        [Header("Confirmations")]
        public Feedback fxFire;
        public Feedback fxLeverClick;
        public Feedback fxLidOpen;
        public Feedback fxChargerSeated;
        public Feedback fxPowderPour;
        public Feedback fxFrizzenSnap;
        public Feedback fxCapClick;
        public Feedback fxBallRoll;
        public Feedback fxBayonetClick;
        public Feedback fxHalfCock;
        public string thresholdId = "1";

        [Header("Errors")]
        public Feedback errDryFire;
        public Feedback errLidClosedSpill;
        public Feedback errMuzzleDown;
        public Feedback errFlashInPan;
        public Feedback errBayonetIn;
        public Feedback errCapOpen;
        public Feedback errDoubleStroke;
        public Feedback errMagazineFull;
        [Tooltip("Optional: powder from one charger, balls from another.")]
        public Feedback errWrongCharger;

        [Header("Forgiveness")]
        [Tooltip("Pushing a charger against a closed butt lid or fore cap pops it open, so a forgotten poke costs a moment instead of a redo.")]
        public bool chargerOpensCaps = true;
        [Tooltip("Seconds the ball tube may stay against a cap that is still swinging open and still count.")]
        public float capGrace = 0.6f;
        [Tooltip("Shut the butt lid and fore cap by themselves once a reload is complete (firing with the cap open still costs rounds).")]
        public bool closeCapsAfterReload = true;

        [Header("Events (for the tutorial, thresholds and death screen)")]
        public UnityEvent onFired = new UnityEvent();
        public UnityEvent onLeverStroked = new UnityEvent();
        public UnityEvent onReloaded = new UnityEvent();
        public UnityEvent onSelfShot = new UnityEvent();

        [Header("Self-inflicted shot")]
        [Tooltip("The player's head. Empty = the main camera.")]
        public Transform head;
        [Tooltip("Muzzle closer than this to the head counts as a shot at oneself.")]
        public float selfShotDistance = 0.3f;
        [Tooltip("...and pointing within this many degrees of the head.")]
        public float selfShotAngle = 40f;
        [Tooltip("Off = the shot is fired but nothing happens to the player.")]
        public bool selfShotKills = true;

        [Header("State (read only)")]
        public bool ballReady;
        public bool primed;
        public bool halfCocked;
        public bool powderIn;
        public bool ballsIn;
        public bool blessedMagazine;

        public bool LidOpen => buttLid == null || buttLid.IsTilted;
        /// <summary>Powder is in the butt, waiting for the balls.</summary>
        public bool PowderIn => powderIn;
        [Tooltip("A charger whose spout slips out of the butt while being tipped stays seated this long.")]
        public float unseatGrace = 0.4f;
        float unseatAt = -1f;
        public bool CapOpen => foreCap != null && foreCap.IsTilted;
        public bool FrizzenOpen => frizzen != null && frizzen.IsTilted;
        public bool BayonetFixed => bayonetSocket != null && bayonetSocket.hasSelection;

        ResourceManager rm;
        PokeToggle lidPoke, capPoke;
        Charger pendingFore;
        float pendingForeUntil;
        Charger seated;
        Charger reloadCharger;   // the charger the current half-done reload came from
        Collider[] ownColliders;

        void Awake()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            ownColliders = GetComponentsInChildren<Collider>(true);
            if (buttLid != null) lidPoke = buttLid.GetComponent<PokeToggle>();
            if (foreCap != null) capPoke = foreCap.GetComponent<PokeToggle>();
        }

        void Update()
        {
            CheckUnseat();
            // A ball tube that was pushed against the closed cap counts once the cap has swung open.
            if (pendingFore == null) return;
            if (Time.time > pendingForeUntil) { pendingFore = null; return; }
            if (!CapOpen) return;
            var c = pendingFore;
            pendingFore = null;
            LoadBalls(c);
        }

        void Start() { rm = ResourceManager.Find(); }

        void OnEnable()
        {
            if (muzzleRaise != null) muzzleRaise.Tilted += OnMuzzleRaised;
            if (lever != null) lever.Tilted += OnLeverStroke;
            if (leverButton != null) leverButton.Used += OnLeverStroke;
            if (trigger != null) trigger.Used += Fire;
            if (halfCockButton != null) halfCockButton.Used += ToggleHalfCock;
            if (frizzen != null) { frizzen.Tilted += OnFrizzenOpened; frizzen.Untilted += OnFrizzenClosed; }
            if (foreCap != null) { foreCap.Tilted += OnCapTurned; foreCap.Untilted += OnCapTurned; }
            if (buttLid != null) buttLid.Tilted += OnLidOpened;
            if (buttZone != null) { buttZone.Hit += OnButtEntered; buttZone.Exited += OnButtExited; }
            if (foreZone != null) foreZone.Hit += OnForeEntered;
            if (bayonetSocket != null) bayonetSocket.selectEntered.AddListener(OnBayonetFixed);
        }

        void OnDisable()
        {
            if (muzzleRaise != null) muzzleRaise.Tilted -= OnMuzzleRaised;
            if (lever != null) lever.Tilted -= OnLeverStroke;
            if (leverButton != null) leverButton.Used -= OnLeverStroke;
            if (trigger != null) trigger.Used -= Fire;
            if (halfCockButton != null) halfCockButton.Used -= ToggleHalfCock;
            if (frizzen != null) { frizzen.Tilted -= OnFrizzenOpened; frizzen.Untilted -= OnFrizzenClosed; }
            if (foreCap != null) { foreCap.Tilted -= OnCapTurned; foreCap.Untilted -= OnCapTurned; }
            if (buttLid != null) buttLid.Tilted -= OnLidOpened;
            if (buttZone != null) { buttZone.Hit -= OnButtEntered; buttZone.Exited -= OnButtExited; }
            if (foreZone != null) foreZone.Hit -= OnForeEntered;
            if (bayonetSocket != null) bayonetSocket.selectEntered.RemoveListener(OnBayonetFixed);
        }

        int Rounds => rm != null ? rm.Get(Res.LoadedRounds) : 0;

        // ---------------- firing cycle ----------------

        void OnMuzzleRaised()
        {
            if (primed || ballReady || Rounds <= 0) return;
            ballReady = true;
            Feedback.PlayIf(fxBallRoll);
        }

        public void OnLeverStroke()
        {
            if (primed) { Feedback.PlayIf(errDoubleStroke); return; }

            if (muzzle != null && Vector3.Dot(muzzle.forward, Vector3.up) < -0.25f)
            {
                ballReady = false;
                Feedback.PlayIf(errMuzzleDown);
                return;
            }

            Feedback.PlayIf(fxLeverClick);
            if (leverSnap != null) leverSnap.Play();
            onLeverStroked.Invoke();
            if (!ballReady || rm == null || !rm.TrySpend(Res.LoadedRounds, 1)) { ballReady = false; return; }

            ballReady = false;
            primed = true;
        }

        public void ToggleHalfCock()
        {
            halfCocked = !halfCocked;
            Feedback.PlayIf(fxHalfCock);
        }

        public void Fire()
        {
            if (halfCocked) { Feedback.PlayIf(fxHalfCock); return; }
            if (BayonetFixed) { Feedback.PlayIf(errBayonetIn); return; }
            if (!primed) { Feedback.PlayIf(errDryFire); return; }

            if (FrizzenOpen)
            {
                primed = false;
                Feedback.PlayIf(errFlashInPan);
                Shake();
                return;
            }
            if (CapOpen)
            {
                primed = false;
                if (rm != null) rm.Add(Res.LoadedRounds, -3);
                Feedback.PlayIf(errCapOpen);
                return;
            }

            primed = false;
            if (ballPrefab != null && muzzle != null)
            {
                Rigidbody ball = Instantiate(ballPrefab, muzzle.position, muzzle.rotation);
                ball.linearVelocity = muzzle.forward * muzzleSpeed;
                var p = ball.GetComponent<Projectile>();
                if (p != null) p.kind = blessedMagazine ? ProjectileKind.Blessed : ProjectileKind.Lead;
                var bc = ball.GetComponent<Collider>();
                if (bc != null && ownColliders != null)
                    foreach (var c in ownColliders) if (c != null) Physics.IgnoreCollision(bc, c);
            }
            Feedback.PlayIf(fxFire);
            if (smoke != null) smoke.RegisterShot(blessedMagazine);
            if (recoil != null) recoil.Play();
            if (grab != null && grab.firstInteractorSelecting is XRBaseInputInteractor hand) hand.SendHapticImpulse(0.9f, 0.12f);
            onFired.Invoke();
            if (!string.IsNullOrEmpty(thresholdId))ThresholdManager.Complete(thresholdId);
            CheckSelfShot();
        }

        void CheckSelfShot()
        {
            if (muzzle == null) return;
            Transform h = head;
            if (h == null && Camera.main != null) h = Camera.main.transform;
            if (h == null) return;
            Vector3 toHead = h.position - muzzle.position;
            if (toHead.magnitude > selfShotDistance) return;
            if (Vector3.Angle(muzzle.forward, toHead) > selfShotAngle) return;
            onSelfShot.Invoke();
            if (selfShotKills) DeathScreen.Die(DeathKind.SelfInflicted);
        }

        void Shake()
        {
            if (shakeAnimator != null && !string.IsNullOrEmpty(shakeTrigger)) shakeAnimator.SetTrigger(shakeTrigger);
        }

        // ---------------- moving parts ----------------

        void OnFrizzenOpened() { Feedback.PlayIf(fxFrizzenSnap); }
        void OnFrizzenClosed() { Feedback.PlayIf(fxFrizzenSnap); }
        void OnCapTurned() { Feedback.PlayIf(fxCapClick); }
        void OnLidOpened() { Feedback.PlayIf(fxLidOpen); }

        void OnBayonetFixed(SelectEnterEventArgs args) { Feedback.PlayIf(fxBayonetClick); }

        // ---------------- reloading ----------------

        void OnButtEntered(GameObject spout)
        {
            var c = spout.GetComponentInParent<Charger>();
            if (c == null) return;
            if (c == seated) { unseatAt = -1f; return; }   // came back within the grace time
            if (seated != null && seated != c) seated.SeatedIn = null;
            unseatAt = -1f;
            seated = c;
            c.SeatedIn = this;
            if (!LidOpen && chargerOpensCaps && lidPoke != null) lidPoke.SetOpen(true);
            if (LidOpen) Feedback.PlayIf(fxChargerSeated);
        }

        void OnButtExited(GameObject spout)
        {
            // Tipping the charger swings the spout about; let it slip out for a moment before unseating.
            var c = spout.GetComponentInParent<Charger>();
            if (c != null && c == seated) unseatAt = Time.time + unseatGrace;
        }

        void CheckUnseat()
        {
            if (unseatAt < 0f || Time.time < unseatAt) return;
            unseatAt = -1f;
            if (seated != null) seated.SeatedIn = null;
            seated = null;
        }

        /// <summary>Called by the charger when it is tipped while its spout is in the butt.</summary>
        public void PourPowder(Charger c)
        {
            if (!LidOpen) { Feedback.PlayIf(errLidClosedSpill); return; }
            if (rm != null && rm.IsFull(Res.LoadedRounds)) { Feedback.PlayIf(errMagazineFull); return; }
            if (powderIn) { Feedback.PlayIf(errMagazineFull); return; }
            if (!c.HasAny() || !c.HasPowder) return;
            if (ballsIn && reloadCharger != null && reloadCharger != c) { Feedback.PlayIf(errWrongCharger); return; }
            reloadCharger = c;
            powderIn = true;
            Feedback.PlayIf(fxPowderPour);
            TryCompleteReload(c);
        }

        void OnForeEntered(GameObject tube)
        {
            var c = tube.GetComponentInParent<Charger>();
            if (c == null || !c.HasAny() || !c.HasBalls) return;
            if (!CapOpen)
            {
                if (!chargerOpensCaps || capPoke == null) return;
                capPoke.SetOpen(true);
                pendingFore = c;
                pendingForeUntil = Time.time + capGrace;
                return;
            }
            LoadBalls(c);
        }

        void LoadBalls(Charger c)
        {
            if (c == null || !c.HasAny() || !c.HasBalls) return;
            if (rm != null && rm.IsFull(Res.LoadedRounds)) { Feedback.PlayIf(errMagazineFull); return; }
            if (powderIn && reloadCharger != null && reloadCharger != c) { Feedback.PlayIf(errWrongCharger); return; }
            if (ballsIn) return;
            Feedback.PlayIf(fxChargerSeated);
            reloadCharger = c;
            ballsIn = true;
            TryCompleteReload(c);
        }

        void TryCompleteReload(Charger c)
        {
            if (!powderIn || !ballsIn) return;
            bool useBlessed = c.blessed;
            CraftStation recipe = useBlessed ? reloadBlessed : reloadPlain;
            if (recipe != null && recipe.TryCraft())
            {
                blessedMagazine = useBlessed;
                powderIn = false;
                ballsIn = false;
                reloadCharger = null;
                if (c == seated) { seated = null; c.SeatedIn = null; }
                if (c.physical) c.UseUp(); else c.Refresh();
                if (closeCapsAfterReload)
                {
                    if (lidPoke != null) lidPoke.SetOpen(false);
                    if (capPoke != null) capPoke.SetOpen(false);
                }
                onReloaded.Invoke();
            }
            else if (recipe != null && recipe.LastFailWasFull)
            {
                Feedback.PlayIf(errMagazineFull);
            }
        }
    }
}
