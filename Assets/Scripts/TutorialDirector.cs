using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Venatio
{
    /// <summary>
    /// Runs the cardinal's briefing as a list of beats. Each beat: does its "On Start" events,
    /// shows its subtitle, plays its recorded line, then waits for the player (come close, grab,
    /// holster, open the book, stroke the lever...) before the next beat. Nothing waits on a timer
    /// except lines with no recording. Click and hold both thumbsticks for 2 s (or Backspace) to skip to the end.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        public enum WaitFor { LineEnds, Seconds, PlayerNear, Grabbed, Holstered, PsalterOpened, Flag }

        [Serializable]
        public class Beat
        {
            public string label = "Beat";
            public string speaker = "VARENNA";
            [TextArea(2, 6)] public string line;
            [Tooltip("Your recording of the line. Empty = the subtitle stays up for a reading time.")]
            public AudioClip clip;
            public UnityEvent onStart = new UnityEvent();

            [Header("Then wait for")]
            public WaitFor waitFor = WaitFor.LineEnds;
            public float seconds = 2f;
            public Transform near;
            public float nearRadius = 1.5f;
            public XRGrabInteractable grabbed;
            public HolsterPin holstered;
            public PsalterBridge psalter;
            public string flag;
            [Tooltip("Shown in grey under the subtitle if the player has not done it after Hint Delay.")]
            public string hint;
            public float hintDelay = 5f;
            public UnityEvent onDone = new UnityEvent();
        }

        [Header("Voice")]
        [Tooltip("An AudioSource on the cardinal's head (Spatial Blend 1).")]
        public AudioSource voice;
        [Tooltip("Bobs a little while he speaks (his head or the whole figure).")]
        public Transform bobTarget;
        public float bobAmount = 0.015f;

        [Header("Subtitles")]
        [Tooltip("Where the subtitle floats (an empty above the desk, between him and the player).")]
        public Transform subtitleAnchor;
        public float letterHeight = 0.035f;
        public Color subtitleColor = new Color(0.95f, 0.92f, 0.85f);
        public Color hintColor = new Color(0.6f, 0.6f, 0.6f);

        [Header("Beats")]
        public bool playOnStart = true;
        public List<Beat> beats = new List<Beat>();
        public UnityEvent onFinished = new UnityEvent();

        [Header("Skip")]
        public InputAction leftGrip = new InputAction("Skip L", InputActionType.Button, "<XRController>{LeftHand}/{Primary2DAxisClick}");
        public InputAction rightGrip = new InputAction("Skip R", InputActionType.Button, "<XRController>{RightHand}/{Primary2DAxisClick}");
        public float skipHold = 2f;
        [Tooltip("What skipping does: give the kit and open the door, for example.")]
        public UnityEvent onSkip = new UnityEvent();

        static readonly HashSet<string> flags = new HashSet<string>();

        TextMesh subtitle, hintText;
        Transform head;
        Vector3 bobRest;
        float gripHeld;
        bool finished;
        int current = -1;

        /// <summary>For UnityEvents: e.g. Kalthoff "On Lever Stroked" → RaiseFlag("lever").</summary>
        public void RaiseFlag(string f) { if (!string.IsNullOrEmpty(f)) flags.Add(f); }

        void OnEnable() { leftGrip.Enable(); rightGrip.Enable(); }
        void OnDisable() { leftGrip.Disable(); rightGrip.Disable(); }

        void Start()
        {
            flags.Clear();
            if (bobTarget != null) bobRest = bobTarget.localPosition;
            subtitle = MakeText("Subtitle", letterHeight, subtitleColor, 0f);
            hintText = MakeText("Hint", letterHeight * 0.7f, hintColor, -letterHeight * 2.2f);
            if (playOnStart) StartCoroutine(Run());
        }

        TextMesh MakeText(string n, float h, Color c, float yOffset)
        {
            var go = new GameObject(n);
            go.transform.SetParent(subtitleAnchor != null ? subtitleAnchor : transform, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            var tm = go.AddComponent<TextMesh>();
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = f;
            go.GetComponent<MeshRenderer>().material = f.material;
            tm.fontSize = 64;
            tm.characterSize = h / 6.4f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            tm.text = "";
            return tm;
        }

        public void Begin()
        {
            if (current < 0) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            for (current = 0; current < beats.Count; current++)
            {
                if (finished) yield break;
                Beat b = beats[current];
                b.onStart.Invoke();
                subtitle.text = Wrap((string.IsNullOrEmpty(b.speaker) ? "" : b.speaker + ": ") + b.line, 52);
                hintText.text = "";

                // Speak.
                if (b.clip != null && voice != null)
                {
                    voice.clip = b.clip;
                    voice.Play();
                    while (voice.isPlaying && !finished) yield return null;
                }
                else if (!string.IsNullOrEmpty(b.line))
                {
                    yield return new WaitForSeconds(1.5f + b.line.Length * 0.055f);
                }

                // Wait for the player.
                float waited = 0f;
                while (!finished && !Done(b, waited))
                {
                    waited += Time.deltaTime;
                    if (!string.IsNullOrEmpty(b.hint) && waited > b.hintDelay) hintText.text = Wrap(b.hint, 60);
                    yield return null;
                }
                if (finished) yield break;
                hintText.text = "";
                b.onDone.Invoke();
            }
            Finish(false);
        }

        bool Done(Beat b, float waited)
        {
            switch (b.waitFor)
            {
                case WaitFor.LineEnds: return true;
                case WaitFor.Seconds: return waited >= b.seconds;
                case WaitFor.PlayerNear:
                    if (b.near == null) return true;
                    if (head == null && Camera.main != null) head = Camera.main.transform;
                    if (head == null) return false;
                    Vector3 d = head.position - b.near.position; d.y = 0f;
                    return d.magnitude < b.nearRadius;
                case WaitFor.Grabbed: return b.grabbed == null || b.grabbed.isSelected;
                case WaitFor.Holstered: return b.holstered == null || b.holstered.IsHolstered;
                case WaitFor.PsalterOpened: return b.psalter == null || b.psalter.IsOpen;
                case WaitFor.Flag: return string.IsNullOrEmpty(b.flag) || flags.Contains(b.flag);
            }
            return true;
        }

        void Finish(bool skipped)
        {
            if (finished) return;
            finished = true;
            if (voice != null) voice.Stop();
            subtitle.text = "";
            hintText.text = "";
            if (skipped) onSkip.Invoke();
            onFinished.Invoke();
        }

        void Update()
        {
            // Face the subtitles to the player.
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head != null && subtitle != null)
            {
                Transform a = subtitle.transform.parent;
                Vector3 look = a.position - head.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.001f) a.rotation = Quaternion.LookRotation(look);
            }

            // Bob with the voice.
            if (bobTarget != null && voice != null)
            {
                float k = voice.isPlaying ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * bobAmount : 0f;
                bobTarget.localPosition = bobRest + Vector3.up * k;
            }

            // Hold both thumbsticks (or Backspace) to skip.
            bool keys = Keyboard.current != null && Keyboard.current.backspaceKey.isPressed;
            if (!finished && (keys || (leftGrip.IsPressed() && rightGrip.IsPressed())))
            {
                gripHeld += Time.deltaTime;
                if (gripHeld >= skipHold) { StopAllCoroutines(); Finish(true); }
            }
            else gripHeld = 0f;
        }

        static string Wrap(string s, int width)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var words = s.Split(' ');
            var sb = new System.Text.StringBuilder();
            int col = 0;
            foreach (var w in words)
            {
                if (col + w.Length > width && col > 0) { sb.Append('\n'); col = 0; }
                else if (col > 0) { sb.Append(' '); col++; }
                sb.Append(w);
                col += w.Length;
            }
            return sb.ToString();
        }
    }
}
