using UnityEngine;
using UnityEngine.InputSystem;

namespace Venatio
{
    /// <summary>
    /// Recording teleprompter: writes the video script in huge letters across the sky, one step at a time.
    /// The board floats high up in the direction you face, so you glance up to read it and look down to act.
    /// Next step: Y on the left controller, or Right Arrow / Page Down. Back: Left Arrow / Page Up.
    /// Hide or show: H. Put it on any empty object; delete it before shipping.
    /// </summary>
    public class SkyScript : MonoBehaviour
    {
        [Tooltip("Metres from your head to the board.")]
        public float distance = 40f;
        [Tooltip("Degrees above the horizon.")]
        public float elevation = 28f;
        [Tooltip("Height of one line of text, in metres. At 40 m, 1.2 reads comfortably.")]
        public float letterHeight = 1.2f;
        [Tooltip("Characters per line before wrapping.")]
        public int wrapAt = 46;
        [Tooltip("Follow the way you face (on) or stay fixed where it first appeared (off).")]
        public bool followYaw = true;
        public float followSpeed = 2f;
        public Color ink = new Color(1f, 0.86f, 0.45f);

        public InputAction next = new InputAction("Next", InputActionType.Button, "<XRController>{LeftHand}/{SecondaryButton}");

        [TextArea(2, 6)]
        public string[] steps =
        {
            "1. Start of the road\nSAY: Steven Xiao, The Hunt. These are my Blessed Arms stories, in the order of my checklist.",
            "2. Walk to Table 1\nSAY: Tutorial Progression: the player starts unarmed, and each station reveals its tools as you reach it. The written explanations live in Justin's psalter. My story is the stations revealing the tools.",
            "3. Grab pistol, pull trigger\nSAY: Error: dry fire, nothing is chambered.",
            "4. Muzzle up, B, trigger\nSAY: Tilt Verb: muzzle up rolls a ball to the gate. Tilt Verb: the lever stroke. The TDD describes a trigger-guard lever; this Lorenzoni has a side loading lever, so for the alpha it is on B. Prop Verb: the trigger fires. Confirmations: ball rolling in, lever click, firing.",
            "5. Four more quick shots\nSAY: Copier: every shot spawns a new ball from one prefab. Multimodal Feedback: spatial sound, muzzle-flash particles, recoil ease, and barrel smoke that thickens with shots in the last five seconds.",
            "6. Point at the floor, press B\nSAY: Error: muzzle down.",
            "7. Muzzle up, B, B again\nSAY: Error: double stroke, the lock refuses a double charge.",
            "8. Press X, then trigger, then X\nSAY: Tilt Verb: the frizzen. Confirmation: frizzen snap. Error: frizzen open, a flash in the pan, and the shake animation, my fifth feedback modality.",
            "9. A, trigger, A\nSAY: Prop Verb: half-cock, the trigger is safe.",
            "10. Put the gun down, pull the trigger\nSAY: Prop verbs only work while the prop is held.",
            "11. Seat the bayonet, pick up the gun, trigger, pull the bayonet out\nSAY: Hitbox Verb: bayonet fix. Confirmation: bayonet click. Error: bayonet in, the gun will not fire.",
            "12. Walk to Table 2",
            "13. Tip the charger at the closed butt\nSAY: Error: lid closed, the powder spills.",
            "14. Poke lid and cap open, seat spout, tip, push tube under barrel\nSAY: Constraint Content and Tilt Verb: the lid slides on its track and the cap turns on its hinge. These are constrained by script; the cork tether and the well crank are physics joints. Hitbox Verbs: seat spout, seat tube. Tilt Verb: powder tip. Confirmations: lid open, cap click, charger seated, powder pour. Crafting Content: the reload recipe, one charger for ten rounds.",
            "15. Click Systems, look at the bandolier\nSAY: Resource Content: eight resources in one manager. Loaded rounds are ten, spare chargers dropped to two, and the bandolier shows the bottles.",
            "16. Tube under the barrel again\nSAY: Error: full magazine.",
            "17. Cap open: muzzle up, B, trigger. Then close cap and lid\nSAY: Error: cap open, three balls spill out.",
            "18. Lead on Husk, Sbilf, Strega\nSAY: Error: unblessed hit. Plain lead only angers them.",
            "19. Click Systems, show Hit Rules\nSAY: Collision Dynamic Content: eight hit rules, projectile kind against monster kind.",
            "20. Walk to Table 3",
            "21. Flask: trigger to uncork, tip it\nSAY: Prop Verb: uncork. Confirmation: flask uncorked. Constraint Content: the cork hangs on its spring tether. Tilt Verb: the flask pour.",
            "22. Dip the tube in the flask, then dip again\nSAY: Hitbox Verb: dip tube. Crafting Content: the bless recipe. Confirmation: blessing glow. Error: already blessed.",
            "23. Reload gold charger, shoot each dummy\nSAY: Collision Dynamic Content: blessed shot beats all three, with gold sparks.",
            "24. Holy water on Husk and Strega\nSAY: Holy water steams on Husk and Strega. Resource Content: the flask's water level drops.",
            "25. Dagger, bayonet, morning star, holy water on it, swing again\nSAY: Hitbox Verbs: dagger and bayonet stab. Confirmation: dagger hit. Error: unblessed morning star, a dull clang. Hitbox Verb: morning star. Confirmation: the bell.",
            "26. Six loose shot, touch the shrine\nSAY: Hitbox Verb: shrine touch. Crafting Content: refill, ten loose shot for one charger. Confirmation: shrine refill.",
            "27. Thorn bush, rosary, three charms, crucifix\nSAY: Resource Content: health shows on the rosary beads. The darkening is mine; the rosary's own highlight is Wyatt's. Crafting Content: penitent prayer, three Fides for three health.",
            "28. Village Well: crank twice, dip, then salt\nSAY: The holy well itself is Wyatt's story; I show my verbs, recipe and errors on it. Tilt Verb: the windlass. Confirmation: windlass creak. Error: unconsecrated well. Tilt Verb: salt pour. Crafting Content: consecrate. Confirmation: salt hissing.",
            "29. Crank the Desecrated Well\nSAY: Error: desecrated well, the water comes up black.",
            "30. Teleport, smooth move, double-flick dash\nSAY: Teleportation. FOV Restriction while moving. Constant Velocity Motion Scheme: a double-flick dash at constant speed.",
            "31. Menu: every slider; Monsters to zero and fire\nSAY: Height Adjustment. FOV Restriction Slider. Tolerance Sliders: dash timing, charger snap, lever stroke. Audio Slider Content: five mixer groups; Monsters at zero, the gunshots stay. The music is Wyatt's; my story is the sliders.",
            "32. Back to the Moaning Husk, then face it\nSAY: Angle-dependent Sound Filtering: muffled behind me, clear in front.",
            "33. Outlines on, Colorblind safe on, three colour sliders\nSAY: Outline Shaders. Colorblindness Outliner. Outliner Sliders for monsters, loot and shrines.",
            "34. Pump once, spray; pump three times, spray; pause, show a glob; fog on, spray\nSAY: Force Interconnections: more pressure reaches farther. Force Dynamics: pump thrust, air drag, heat updraft, wind and adhesion. With fog, the globs drift and cool faster.",
            "35. Close\nSAY: That's every story on my checklist. Thanks for watching."
        };

        int index;
        bool shown = true;
        TextMesh text;
        Transform head;
        float yaw;

        void Awake()
        {
            var go = new GameObject("Sky Script Text");
            go.transform.SetParent(transform, false);
            text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontSize = 64;
            text.characterSize = letterHeight / 6.4f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Left;
            text.color = ink;
            var mr = go.GetComponent<MeshRenderer>();
            if (font != null) mr.sharedMaterial = font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Show();
        }

        void OnEnable() { next.Enable(); }
        void OnDisable() { next.Disable(); }

        void Update()
        {
            var kb = Keyboard.current;
            if (next.WasPressedThisFrame() || (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)))
                Step(1);
            if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame))
                Step(-1);
            if (kb != null && kb.hKey.wasPressedThisFrame)
            {
                shown = !shown;
                text.gameObject.SetActive(shown);
            }
            Place(Time.deltaTime);
        }

        void Step(int d)
        {
            index = Mathf.Clamp(index + d, 0, steps.Length - 1);
            Show();
        }

        void Show()
        {
            if (steps == null || steps.Length == 0) { text.text = ""; return; }
            text.characterSize = letterHeight / 6.4f;
            text.text = Wrap(steps[index]) + "\n\n(" + (index + 1) + " / " + steps.Length + ")";
        }

        void Place(float dt)
        {
            if (head == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                head = cam.transform;
                yaw = head.eulerAngles.y;
            }
            if (followYaw) yaw = Mathf.LerpAngle(yaw, head.eulerAngles.y, 1f - Mathf.Exp(-followSpeed * dt));
            Quaternion look = Quaternion.Euler(-elevation, yaw, 0f);
            Vector3 dir = look * Vector3.forward;
            transform.position = head.position + dir * distance;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        string Wrap(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                int col = 0;
                foreach (var word in para.Split(' '))
                {
                    if (col > 0 && col + 1 + word.Length > wrapAt) { sb.Append('\n'); col = 0; }
                    else if (col > 0) { sb.Append(' '); col++; }
                    sb.Append(word);
                    col += word.Length;
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }
    }
}
