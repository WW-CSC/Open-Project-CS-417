using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Venatio
{
    public enum DeathKind { Slain, SelfInflicted }

    /// <summary>
    /// The three full-view screens: death, self-inflicted death, and reconsecration (respawn).
    /// Builds its own UI at runtime in front of the camera, so nothing has to be laid out by hand.
    ///
    /// While a screen is up the camera draws only the UI layer on black, the world is paused
    /// (Time.timeScale = 0) and every sound is paused except this script's own.
    ///
    /// Call DeathScreen.Die(DeathKind.Slain) from anywhere. If no DeathScreen is in the scene,
    /// one is made with default settings.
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
        public Color inkBrown = new Color(0.55f, 0.18f, 0.12f);
        public Color gold = new Color(0.86f, 0.68f, 0.32f);
        public Color footerGrey = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("How far in front of the eyes the text floats.")]
        public float textDistance = 1.6f;

        [Header("Sound (record or pick your own; all optional)")]
        public AudioClip deathBell;
        public AudioClip selfInflictedSound;
        public AudioClip reconsecrateSound;
        [Range(0f, 1f)] public float volume = 0.8f;

        [Header("Timing (seconds)")]
        public float slainHold = 6.5f;
        public float selfHold = 9f;
        public float reconsecrateHold = 4f;
        public float fadeIn = 1.5f;

        bool busy;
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

        public void StartDeath(DeathKind kind)
        {
            if (busy) return;
            StartCoroutine(Run(kind));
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
            Set(sub, "post hoc autem iudicium", deathWhite, 56, bodyFont);
            yield return Fade(sub, 0f, 1f, 1.5f);
            yield return Wait(0.9f);
            sub.text = "post hoc autem iudicium<alpha=#00>?";
            yield return FadeQuestionMark(1.2f);
            Set(footer, "and after this, judgment?", footerGrey, 34, bodyFont);
            yield return Fade(footer, 0f, 1f, 1f);
            yield return Wait(Mathf.Max(0f, slainHold - 6.2f));
            yield return FadeAll(1.2f);
        }

        IEnumerator SelfInflicted()
        {
            // No bell, no title. A long silence first.
            yield return Wait(2.0f);
            Play(selfInflictedSound);
            Set(sub, "ab incursu, et daemonio meridiano", inkBrown, 56, bodyFont);
            yield return Fade(sub, 0f, 1f, 2.0f);
            Set(footer, "Psalm XC: of invasion, or of the noonday devil", footerGrey, 30, bodyFont);
            yield return Fade(footer, 0f, 1f, 1.2f);
            yield return Wait(2.0f);
            yield return FadeAll(1.5f);
            Set(title, "Quis te reducet?", deathWhite, 96, titleFont);
            yield return Fade(title, 0f, 1f, 2.0f);
            Set(footer, "Who will bring you home?", footerGrey, 34, bodyFont);
            yield return Fade(footer, 0f, 1f, 1.2f);
            yield return Wait(Mathf.Max(1.5f, selfHold - 12f));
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

            Play(reconsecrateSound);
            Set(title, "ASPERGES ME", gold, 104, titleFont);
            yield return Fade(title, 0f, 1f, 1.2f);
            Set(sub, "Domine, hyssopo, et mundabor", gold, 52, bodyFont);
            yield return Fade(sub, 0f, 1f, 1.2f);
            Set(footer, "Thou shalt sprinkle me with hyssop, O Lord, and I shall be cleansed.", footerGrey, 30, bodyFont);
            yield return Fade(footer, 0f, 1f, 1f);
            yield return Wait(reconsecrateHold);
            yield return FadeAll(1f);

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

        // ---------------- respawn ----------------

        bool MovePlayerToCheckpoint()
        {
            Transform cp = Checkpoint.Current;
            if (cp == null) return false;
            if (origin == null) origin = FindFirstObjectByType<XROrigin>();
            if (origin == null) return false;

            var cc = origin.GetComponent<CharacterController>();
            bool ccOn = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            origin.MatchOriginUpCameraForward(Vector3.up, cp.forward);
            origin.MoveCameraToWorldLocation(cp.position + Vector3.up * origin.CameraInOriginSpaceHeight);
            if (cc != null) cc.enabled = ccOn;

            if (clearMonstersRadius > 0f)
            {
                foreach (var mob in FindObjectsByType<Mob>(FindObjectsSortMode.None))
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

        IEnumerator FadeQuestionMark(float time)
        {
            float k = 0f;
            while (k < time)
            {
                k += Time.unscaledDeltaTime;
                int a = Mathf.RoundToInt(Mathf.Clamp01(k / time) * 255f);
                sub.text = "post hoc autem iudicium<alpha=#" + a.ToString("X2") + ">?";
                yield return null;
            }
            sub.text = "post hoc autem iudicium?";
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
