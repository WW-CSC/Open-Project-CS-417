using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Venatio
{
    public enum DeathKind { Slain, SelfInflicted }

    /// <summary>
    /// The full-view screens, all in Latin: death (MORTUUS ES), self-inflicted death (ab incursu...),
    /// the resurrection screen after either (ASPERGES ME on black; switched off by default but kept),
    /// and the reconsecration screen (ASPERGES ME in gold over a dimmed world) when a holy well or
    /// church is reconsecrated. Builds its own UI at runtime in front of the camera.
    ///
    /// While a death screen is up the camera draws only the UI layer on black, the world is paused
    /// (Time.timeScale = 0) and every sound is paused except this script's own.
    /// The reconsecration screen does not pause anything.
    ///
    /// Call DeathScreen.Die(DeathKind.Slain) or DeathScreen.Reconsecrated() from anywhere.
    /// If no DeathScreen is in the scene, one is made with default settings.
    /// </summary>
    public class DeathScreen : MonoBehaviour
    {
        public static DeathScreen Instance { get; private set; }
        public static bool Busy => Instance != null && Instance.busy;

        [Header("Player")]
        [Tooltip("Empty = the XR Origin in the scene.")]
        public XROrigin origin;
        [Tooltip("Monsters this close to the respawn point are removed when the player rises.")]
        public float clearMonstersRadius = 12f;
        [Tooltip("Self-inflicted death also empties Fides.")]
        public bool selfInflictedClearsFides = true;

        [Header("Look")]
        public TMP_FontAsset titleFont;
        public TMP_FontAsset bodyFont;
        public Color deathWhite = new Color(0.92f, 0.9f, 0.86f);
        [Tooltip("The question mark on the death screen.")]
        public Color questionRed = new Color(0.8f, 0.06f, 0.04f);
        [Tooltip("All the text on the self-inflicted death screen.")]
        public Color darkRed = new Color(0.5f, 0.04f, 0.03f);
        public Color gold = new Color(0.86f, 0.68f, 0.32f);
        [Tooltip("How far in front of the eyes the text floats.")]
        public float textDistance = 1.6f;

        [Header("Sound (record or pick your own; all optional)")]
        public AudioClip deathBell;
        public AudioClip selfInflictedSound;
        [Tooltip("Played with the resurrection screen (only if it is shown).")]
        public AudioClip reconsecrateSound;
        [Tooltip("A choir, organ or bell for the reconsecration of a well or church. Pick a recording you have the rights to.")]
        public AudioClip reconsecrateChoir;
        [Range(0f, 1f)] public float volume = 0.8f;

        [Header("Resurrection screen (after death)")]
        [Tooltip("Off: after a death the player simply wakes at the last checkpoint. The screen's code is kept.")]
        public bool showResurrectionScreen = false;

        [Header("Reconsecration screen (well or church)")]
        [Range(0f, 1f)] public float dimAmount = 0.6f;
        public float reconsecrateHoldTime = 4f;

        [Header("Timing (seconds)")]
        public float slainHold = 6.5f;
        public float selfHold = 9f;
        public float reconsecrateHold = 4f;
        public float fadeIn = 1.5f;

        bool busy;
        Coroutine blessing;
        Camera cam;
        int savedMask;
        CameraClearFlags savedClear;
        Color savedBg;
        Canvas blackCanvas, textCanvas;
        Image black;
        TextMeshProUGUI title, sub, footer;
        AudioSource voice;

        public static void Die(DeathKind kind)
        {
            if (Instance == null) new GameObject("Death Screen (auto)").AddComponent<DeathScreen>();
            Instance.StartDeath(kind);
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.ignoreListenerPause = true;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            if (busy) RestoreWorld();
            Instance = null;
        }

        /// <summary>The gold ASPERGES ME over a dimmed world, with the choir. For a well or church made holy again.</summary>
        public static void Reconsecrated()
        {
            if (Instance == null) new GameObject("Death Screen (auto)").AddComponent<DeathScreen>();
            Instance.StartReconsecration();
        }

        public void StartDeath(DeathKind kind)
        {
            if (busy) return;
            if (blessing != null) { StopCoroutine(blessing); blessing = null; }
            StartCoroutine(Run(kind));
        }

        public void StartReconsecration()
        {
            if (busy) return;
            if (blessing != null) StopCoroutine(blessing);
            blessing = StartCoroutine(Blessing());
        }

        IEnumerator Run(DeathKind kind)
        {
            busy = true;
            BuildIfNeeded();
            if (cam == null) { busy = false; yield break; }

            // Cut to black and silence.
            savedMask = cam.cullingMask;
            savedClear = cam.clearFlags;
            savedBg = cam.backgroundColor;
            cam.cullingMask = 1 << LayerMask.NameToLayer("UI");
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            blackCanvas.gameObject.SetActive(true);
            textCanvas.gameObject.SetActive(true);
            black.color = Color.black;
            Clear();

            if (kind == DeathKind.Slain) yield return Slain();
            else yield return SelfInflicted();

            yield return Reconsecrate(kind);

            RestoreWorld();
            busy = false;
        }

        // ---------------- the three screens ----------------

        IEnumerator Slain()
        {
            yield return Wait(0.6f);
            Play(deathBell);
            Set(title, "MORTUUS ES", deathWhite, 110, titleFont);
            yield return Fade(title, 0f, 1f, 1.2f);
            yield return Wait(1.0f);
            // The "?" is in the line from the start, fully see-through, so the centred line never shifts.
            Set(sub, QuestionLine(0), deathWhite, 56, bodyFont);
            yield return Fade(sub, 0f, 1f, 1.5f);
            yield return Wait(0.9f);
            yield return FadeQuestionMark(1.2f);
            yield return Wait(Mathf.Max(0f, slainHold - 5.2f));
            yield return FadeAll(1.2f);
        }

        IEnumerator SelfInflicted()
        {
            // No bell, no fade-in: the question is simply there.
            Play(selfInflictedSound);
            Set(sub, "Quis te reducet?", darkRed, 96, titleFont);   // the middle line, so it sits at eye level
            sub.alpha = 1f;
            yield return Wait(Mathf.Max(3f, selfHold - 2f));
            yield return FadeAll(1.5f);
        }

        IEnumerator Reconsecrate(DeathKind kind)
        {
            Clear();
            yield return Wait(0.5f);

            // Move and restore the player while the screen is still black.
            bool moved = MovePlayerToCheckpoint();
            var rm = ResourceManager.Find();
            if (rm != null)
            {
                rm.Set(Res.Health, rm.Max(Res.Health));
                if (kind == DeathKind.SelfInflicted && selfInflictedClearsFides) rm.Set(Res.Fides, 0);
            }

            if (showResurrectionScreen) yield return ResurrectionText();
            else yield return Wait(0.5f);

            if (!moved)
            {
                // No checkpoint in this scene yet: start the scene again, as Player.Die() did.
                RestoreWorld();
                busy = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield break;
            }

            // Bring the world back and lift the black.
            cam.cullingMask = savedMask;
            cam.clearFlags = savedClear;
            cam.backgroundColor = savedBg;
            textCanvas.gameObject.SetActive(false);
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                black.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / fadeIn));
                yield return null;
            }
        }

        IEnumerator ResurrectionText()
        {
            Play(reconsecrateSound);
            Set(title, "ASPERGES ME", gold, 104, titleFont);
            yield return Fade(title, 0f, 1f, 1.2f);
            Set(sub, "Domine, hyssopo, et mundabor", gold, 52, bodyFont);
            yield return Fade(sub, 0f, 1f, 1.2f);
            yield return Wait(reconsecrateHold);
            yield return FadeAll(1f);
        }

        // The well or church is holy again: dim the world, gold Latin, the choir. Nothing pauses.
        IEnumerator Blessing()
        {
            BuildIfNeeded();
            if (cam == null) { blessing = null; yield break; }
            blackCanvas.gameObject.SetActive(true);
            textCanvas.gameObject.SetActive(true);
            Clear();
            black.color = new Color(0f, 0f, 0f, 0f);
            if (reconsecrateChoir != null) voice.PlayOneShot(reconsecrateChoir, volume);

            Set(title, "ASPERGES ME", gold, 104, titleFont);
            Set(sub, "Domine, hyssopo, et mundabor", gold, 52, bodyFont);
            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 1.2f);
                black.color = new Color(0f, 0f, 0f, dimAmount * k);
                title.alpha = k;
                sub.alpha = Mathf.Clamp01(k * 1.5f - 0.5f);
                yield return null;
            }
            yield return Wait(reconsecrateHoldTime);
            t = 0f;
            while (t < 1.5f)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / 1.5f);
                black.color = new Color(0f, 0f, 0f, dimAmount * k);
                title.alpha = k;
                sub.alpha = k;
                yield return null;
            }
            Clear();
            if (!busy)
            {
                blackCanvas.gameObject.SetActive(false);
                textCanvas.gameObject.SetActive(false);
            }
            blessing = null;
        }

        // ---------------- respawn ----------------

        bool MovePlayerToCheckpoint()
        {
            Transform cp = Checkpoint.Current;
            if (cp == null) return false;
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            if (origin == null) return false;

            var cc = origin.GetComponent<CharacterController>();
            bool ccOn = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            origin.MatchOriginUpCameraForward(Vector3.up, cp.forward);
            origin.MoveCameraToWorldLocation(cp.position + Vector3.up * origin.CameraInOriginSpaceHeight);
            if (cc != null) cc.enabled = ccOn;

            if (clearMonstersRadius > 0f)
            {
                foreach (var mob in SceneFind.All<Mob>())
                    if (mob != null && Vector3.Distance(mob.transform.position, cp.position) < clearMonstersRadius)
                        Destroy(mob.gameObject);
            }
            return true;
        }

        void RestoreWorld()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (cam != null && cam.cullingMask == 1 << LayerMask.NameToLayer("UI"))
            {
                cam.cullingMask = savedMask;
                cam.clearFlags = savedClear;
                cam.backgroundColor = savedBg;
            }
            if (blackCanvas != null) blackCanvas.gameObject.SetActive(false);
            if (textCanvas != null) textCanvas.gameObject.SetActive(false);
        }

        // ---------------- UI ----------------

        void BuildIfNeeded()
        {
            cam = Camera.main;
            if (cam == null) return;
            if (blackCanvas != null && blackCanvas.transform.parent == cam.transform) return;
            if (blackCanvas != null) Destroy(blackCanvas.gameObject);
            if (textCanvas != null) Destroy(textCanvas.gameObject);

            int ui = LayerMask.NameToLayer("UI");

            blackCanvas = MakeCanvas("Death Black", 0.15f, 32000, ui, 0.0005f, 6000);
            var bgo = new GameObject("Black", typeof(RectTransform), typeof(Image));
            bgo.layer = ui;
            bgo.transform.SetParent(blackCanvas.transform, false);
            Stretch(bgo.GetComponent<RectTransform>());
            black = bgo.GetComponent<Image>();
            black.color = Color.black;
            black.raycastTarget = false;
            // Draw over anything in front of the eyes (needed when the world stays visible behind the dim).
            var over = new Material(Graphic.defaultGraphicMaterial);
            over.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            black.material = over;

            textCanvas = MakeCanvas("Death Text", textDistance, 32001, ui, 0.001f * textDistance / 1.6f, 3000);
            // 1 unit = 1 mm at 1.6 m. A 110-unit title is 11 cm tall there.
            title = MakeText(textCanvas, "Title", new Vector2(0, 150));
            sub = MakeText(textCanvas, "Sub", new Vector2(0, 0));
            footer = MakeText(textCanvas, "Footer", new Vector2(0, -110));

            blackCanvas.gameObject.SetActive(false);
            textCanvas.gameObject.SetActive(false);
        }

        Canvas MakeCanvas(string n, float distance, int order, int layer, float scale, float sizePx)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Canvas));
            go.layer = layer;
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, distance);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = order;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(sizePx, sizePx);
            return c;
        }

        TextMeshProUGUI MakeText(Canvas c, string n, Vector2 pos)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = c.gameObject.layer;
            go.transform.SetParent(c.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(2600, 160);
            rt.anchoredPosition = pos;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.richText = true;
            t.text = "";
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void Set(TextMeshProUGUI t, string text, Color col, float size, TMP_FontAsset font)
        {
            if (font != null) t.font = font;
            if (t.fontMaterial != null) t.fontMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            t.text = text;
            t.fontSize = size;
            t.color = new Color(col.r, col.g, col.b, 0f);
            t.characterSpacing = t == title ? 12f : 2f;
        }

        void Clear()
        {
            foreach (var t in new[] { title, sub, footer }) { t.text = ""; t.alpha = 0f; }
        }

        IEnumerator Fade(TextMeshProUGUI t, float from, float to, float time)
        {
            float k = 0f;
            while (k < time)
            {
                k += Time.unscaledDeltaTime;
                t.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(k / time));
                yield return null;
            }
            t.alpha = to;
        }

        string QuestionLine(int alpha)
        {
            return "post hoc autem iudicium<color=#" + ColorUtility.ToHtmlStringRGB(questionRed) + alpha.ToString("X2") + ">?</color>";
        }

        IEnumerator FadeQuestionMark(float time)
        {
            float k = 0f;
            while (k < time)
            {
                k += Time.unscaledDeltaTime;
                sub.text = QuestionLine(Mathf.RoundToInt(Mathf.Clamp01(k / time) * 255f));
                yield return null;
            }
            sub.text = QuestionLine(255);
        }

        IEnumerator FadeAll(float time)
        {
            float a0 = title.alpha, a1 = sub.alpha, a2 = footer.alpha;
            float k = 0f;
            while (k < time)
            {
                k += Time.unscaledDeltaTime;
                float f = 1f - Mathf.Clamp01(k / time);
                title.alpha = a0 * f; sub.alpha = a1 * f; footer.alpha = a2 * f;
                yield return null;
            }
            Clear();
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        void Play(AudioClip c)
        {
            if (c != null) voice.PlayOneShot(c, volume);
        }
    }
}
