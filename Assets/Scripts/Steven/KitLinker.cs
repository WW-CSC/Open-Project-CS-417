using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace Venatio
{
    /// <summary>
    /// Put on the root of the Blessed Arms Kit prefab. When the kit is dropped into any scene
    /// (Level 1, the tutorial), it connects itself to that scene's XR Origin, pistol, Player and
    /// shrines at startup, so nobody has to fill in links by hand and Wyatt's scene file is not edited.
    ///
    /// Every link it makes is only filled if the field is still empty, so anything set by hand wins.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class KitLinker : MonoBehaviour
    {
        [Header("Rig")]
        [Tooltip("Fill empty links on the menu, dash, rest-frame skybox and body anchor in this kit.")]
        public bool linkRig = true;

        [Header("Holsters (inside this kit)")]
        public Transform pistolHolster;
        [Tooltip("Give the scene's Kalthoff pistol a Holster Pin pointing at Pistol Holster.")]
        public bool holsterPistol = true;
        public bool pistolStartsHolstered = true;

        [Header("Rosary")]
        [Tooltip("The rosary in this kit. Its Position/Rotation/Scale must be the wrist offset (the values it had under Left Controller).")]
        public Transform rosary;
        [Tooltip("Empty = the hand the scene's Fingertip follows, else an object named 'Left Controller'.")]
        public Transform leftHand;

        [Header("Player")]
        [Tooltip("Add a Player Health Bridge to the Player if the scene has none.")]
        public bool addHealthBridge = true;
        [Tooltip("Make the player's start position the first respawn point.")]
        public bool checkpointAtStart = true;

        [Header("Shrines (Wyatt's Shrine script)")]
        [Tooltip("Praying at a shrine: tops up blessed chargers, heals, completes its threshold, and makes the spot a respawn point.")]
        public bool wireShrines = true;
        public int shrineBlessedChargers = 2;
        public bool shrineHeals = true;

        [Header("Monsters")]
        [Tooltip("Let the player's capsule pass through monsters and never stand on them (StayGrounded on the XR Origin).")]
        public bool keepPlayerGrounded = true;
        [Tooltip("Give every monster a MiracleTarget so Justin's psalter miracles reach it.")]
        public bool miracleTargets = true;

        [Header("Reconsecration")]
        [Tooltip("Show the gold ASPERGES ME screen when a holy well or church in this scene is reconsecrated.")]
        public bool reconsecrationScreen = true;

        [Header("Outlines")]
        [Tooltip("Add an Outliner to every Mob, Shrine, chapel and pickup that has none (checked every second, so spawned monsters get one too).")]
        public bool autoOutlines = true;
        public Material outlineMaterial;

        XROrigin origin;
        Transform shrinePoint;
        StayGrounded grounded;
        readonly System.Collections.Generic.HashSet<Mob> seenMobs = new System.Collections.Generic.HashSet<Mob>();

        void Awake()
        {
            origin = FindAnyObjectByType<XROrigin>();
            var vignette = FindAnyObjectByType<TunnelingVignetteController>();
            var pistol = FindAnyObjectByType<KalthoffPistol>();

            if (linkRig)
            {
                foreach (var m in GetComponentsInChildren<SettingsMenu>(true))
                {
                    if (m.origin == null) m.origin = origin;
                    if (m.vignette == null) m.vignette = vignette;
                    if (pistol != null)
                    {
                        if (m.snapZones == null || m.snapZones.Length == 0 || m.snapZones[0] == null)
                            m.snapZones = new[] { pistol.buttZone, pistol.foreZone };
                        if (m.leverVerb == null) m.leverVerb = pistol.lever;
                    }
                }
                foreach (var d in GetComponentsInChildren<DoubleFlickDash>(true))
                {
                    if (d.origin == null) d.origin = origin;
                    if (d.vignette == null) d.vignette = vignette;
                }
                foreach (var r in GetComponentsInChildren<RestFrameSkybox>(true))
                    if (r.origin == null && origin != null) r.origin = origin.transform;
                foreach (var b in GetComponentsInChildren<BodyAnchor>(true))
                    if (b.head == null && origin != null && origin.Camera != null) b.head = origin.Camera.transform;
            }

            if (rosary != null)
            {
                Transform hand = leftHand;
                if (hand == null)
                {
                    var ft = FindAnyObjectByType<Fingertip>();
                    if (ft != null) hand = ft.hand;
                }
                if (hand == null && origin != null)
                    foreach (var t in origin.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Left Controller" || t.name == "Left Hand") { hand = t; break; }
                if (hand != null) rosary.SetParent(hand, false);
                else Debug.LogWarning("KitLinker: no left hand found for the rosary.", this);
            }

            if (holsterPistol && pistol != null && pistolHolster != null)
            {
                var pin = pistol.GetComponent<HolsterPin>();
                if (pin == null)
                {
                    pin = pistol.gameObject.AddComponent<HolsterPin>();
                    pin.mustBeEquippedFirst = false;
                    pin.startHolstered = pistolStartsHolstered;
                }
                if (pin.holster == null) pin.holster = pistolHolster;
            }

            if (keepPlayerGrounded && origin != null && origin.GetComponent<CharacterController>() != null)
            {
                grounded = origin.GetComponent<StayGrounded>();
                if (grounded == null) grounded = origin.gameObject.AddComponent<StayGrounded>();
            }

            if (addHealthBridge && FindAnyObjectByType<PlayerHealthBridge>() == null)
            {
                var p = FindAnyObjectByType<Player>();
                if (p != null) p.gameObject.AddComponent<PlayerHealthBridge>();
            }

            if (checkpointAtStart && origin != null)
            {
                var go = new GameObject("Checkpoint (start)");
                go.transform.SetPositionAndRotation(FeetPosition(), FacingRotation());
                var cp = go.AddComponent<Checkpoint>();
                cp.radius = 0f;
                cp.setOnStart = true;
            }
        }

        void Start()
        {
            if (wireShrines)
            {
                shrinePoint = new GameObject("Checkpoint (last shrine)").transform;
                var cp = shrinePoint.gameObject.AddComponent<Checkpoint>();
                cp.radius = 0f;
                foreach (var s in SceneFind.All<Shrine>(true))
                {
                    var xi = s.GetComponent<XRSimpleInteractable>();
                    if (xi == null) continue;
                    Shrine shrine = s;
                    xi.selectEntered.AddListener(_ => OnShrine(shrine));
                }
            }
            if (reconsecrationScreen)
            {
                foreach (var w in SceneFind.All<ConsicrationObject>(true))
                {
                    var well = w;
                    well.onWellRestored.AddListener(() => DeathScreen.Reconsecrated());
                }
                foreach (var w in SceneFind.All<HolyWell>(true))
                    w.onConsecrated.AddListener(() => DeathScreen.Reconsecrated());
            }

            if (autoOutlines)
            {
                // Shrines and chapels do not come and go: outline them once.
                foreach (var s in SceneFind.All<Shrine>()) AddOutline(s, OutlineCategory.Shrine);
                foreach (var c in SceneFind.All<ChapelSaveInteractable>()) AddOutline(c, OutlineCategory.Shrine);
            }
            StartCoroutine(WatchLoop());
        }

        void OnShrine(Shrine s)
        {
            var rm = ResourceManager.Find();
            if (rm != null)
            {
                if (rm.Get(Res.BlessedChargers) < shrineBlessedChargers) rm.Set(Res.BlessedChargers, shrineBlessedChargers);
                if (shrineHeals) rm.Set(Res.Health, rm.Max(Res.Health));
            }
            if (!string.IsNullOrEmpty(s.thresholdId)) ThresholdManager.Complete(s.thresholdId);

            if (shrinePoint != null && origin != null)
            {
                shrinePoint.SetPositionAndRotation(FeetPosition(), FacingRotation());
                shrinePoint.GetComponent<Checkpoint>().Set();
            }
        }

        Vector3 FeetPosition()
        {
            if (origin == null) return transform.position;
            Vector3 p = origin.Camera != null ? origin.Camera.transform.position : origin.transform.position;
            p.y = origin.transform.position.y;
            return p;
        }

        Quaternion FacingRotation()
        {
            if (origin == null || origin.Camera == null) return Quaternion.identity;
            Vector3 f = origin.Camera.transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.001f ? Quaternion.LookRotation(f) : Quaternion.identity;
        }

        // One slow sweep for things that spawn during play (monsters, dropped chargers, pickups).
        // Every two seconds, not every frame, so it never shows up as a hitch.
        IEnumerator WatchLoop()
        {
            var wait = new WaitForSeconds(2f);
            while (true)
            {
                foreach (var m in SceneFind.All<Mob>())
                {
                    if (m == null || !seenMobs.Add(m)) continue;
                    if (autoOutlines) AddOutline(m, OutlineCategory.Monster);
                    if (grounded != null) grounded.Ignore(m);
                    if (miracleTargets && m.GetComponent<MobMiracleReceiver>() == null)
                        m.gameObject.AddComponent<MobMiracleReceiver>();   // adds the MiracleTarget too
                }
                if (autoOutlines)
                {
                    yield return null;   // spread the work over two frames
                    foreach (var c in SceneFind.All<Charger>()) if (!c.Spent) AddOutline(c, OutlineCategory.Loot);
                    foreach (var p in SceneFind.All<ResourcePickup>()) AddOutline(p, OutlineCategory.Loot);
                }
                yield return wait;
            }
        }

        void AddOutline(Component c, OutlineCategory cat)
        {
            if (c == null || c.GetComponentInParent<Outliner>() != null) return;
            var o = c.gameObject.AddComponent<Outliner>();
            o.category = cat;
            o.outlineTemplate = outlineMaterial;
        }
    }
}
