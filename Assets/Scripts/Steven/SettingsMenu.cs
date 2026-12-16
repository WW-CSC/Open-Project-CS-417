using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace Venatio
{
    /// <summary>
    /// The pause menu's settings page. Builds its own rows of sliders at start, so the only setup is
    /// a world-space Canvas with a TrackedDeviceGraphicRaycaster. Applies every setting live:
    /// Height Adjustment, FOV Restriction Slider, three Tolerance Sliders, five Audio Sliders,
    /// the Outline toggle, the Colorblindness palette and three Outliner Sliders.
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        [Header("What the settings drive")]
        public XROrigin origin;
        public TunnelingVignetteController vignette;
        public AudioMixer mixer;
        [Tooltip("The two charger seating zones on the pistol.")]
        public HitboxVerb[] snapZones;
        public TiltVerb leverVerb;

        [Header("Look")]
        public Color panelColor = new Color(0.07f, 0.06f, 0.05f, 0.92f);
        public Color inkColor = new Color(0.93f, 0.88f, 0.78f);
        public Color barColor = new Color(0.55f, 0.18f, 0.12f);
        public Font font;

        readonly List<Action> refreshers = new List<Action>();

        void Awake()
        {
            HuntSettings.Load();
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            if (vignette == null) vignette = FindAnyObjectByType<TunnelingVignetteController>();
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void Start()
        {
            ApplyAll();
        }

        void LateUpdate()
        {
            // Height Adjustment: raise or lower the whole tracked space.
            if (origin == null || origin.CameraFloorOffsetObject == null) return;
            var t = origin.CameraFloorOffsetObject.transform;
            // Floor tracking: the headset already reports real height, so the base is 0.
            // Device tracking: the XR Origin's own Camera Y Offset is the base.
            float baseY = origin.CurrentTrackingOriginMode == TrackingOriginModeFlags.Floor ? 0f : origin.CameraYOffset;
            Vector3 p = t.localPosition;
            float want = baseY + HuntSettings.HeightOffset;
            if (!Mathf.Approximately(p.y, want)) t.localPosition = new Vector3(p.x, want, p.z);
        }

        void ApplyAll()
        {
            if (vignette != null)
            {
                vignette.defaultParameters.apertureSize = HuntSettings.VignetteAperture;
                vignette.defaultParameters.featheringEffect = HuntSettings.VignetteSoftness;
                foreach (var p in vignette.locomotionVignetteProviders)
                    if (p != null && p.overrideDefaultParameters) p.overrideDefaultParameters = false;
            }
            if (snapZones != null)
                foreach (var z in snapZones) if (z != null) z.SetRadius(HuntSettings.SnapRadius);
            if (leverVerb != null) leverVerb.SetTrigger(HuntSettings.LeverAngle);
            if (mixer != null)
            {
                SetVolume("MusicVol", HuntSettings.Music);
                SetVolume("WeaponsVol", HuntSettings.Weapons);
                SetVolume("MonstersVol", HuntSettings.Monsters);
                SetVolume("VoiceVol", HuntSettings.Voice);
                SetVolume("AmbienceVol", HuntSettings.Ambience);
            }
            HuntSettings.Save();
            HuntSettings.Notify();
        }

        void SetVolume(string param, float v01)
        {
            float db = v01 <= 0.0001f ? -80f : Mathf.Log10(v01) * 20f;
            mixer.SetFloat(param, db);
        }

        // ---------------- building the page ----------------

        RectTransform column;
        int rowIndex;

        void Build()
        {
            var rt = GetComponent<RectTransform>();
            if (rt == null) return;
            rt.sizeDelta = new Vector2(1100f, 760f);

            var bg = gameObject.GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = panelColor;

            Label(rt, "Optiones", new Vector2(0f, 340f), 44, TextAnchor.MiddleCenter, new Vector2(1000f, 60f));

            column = Column(rt, new Vector2(-270f, 0f));
            rowIndex = 0;
            SectionHeader("Comfort");
            Row("Height", -0.5f, 0.5f, () => HuntSettings.HeightOffset, v => HuntSettings.HeightOffset = v, v => (v >= 0 ? "+" : "") + v.ToString("0.00") + " m");
            Row("Vignette", 0.3f, 1f, () => 1.3f - HuntSettings.VignetteAperture, v => HuntSettings.VignetteAperture = 1.3f - v, v => v <= 0.31f ? "off" : Mathf.RoundToInt((v - 0.3f) / 0.7f * 100f) + "%");
            SectionHeader("Tolerance");
            Row("Dash timing", 0.2f, 0.7f, () => HuntSettings.DashWindow, v => HuntSettings.DashWindow = v, v => v.ToString("0.00") + " s");
            Row("Charger snap", 0.03f, 0.14f, () => HuntSettings.SnapRadius, v => HuntSettings.SnapRadius = v, v => Mathf.RoundToInt(v * 100f) + " cm");
            Row("Lever stroke", 45f, 150f, () => HuntSettings.LeverAngle, v => HuntSettings.LeverAngle = v, v => Mathf.RoundToInt(v) + "°");

            column = Column(rt, new Vector2(270f, 0f));
            rowIndex = 0;
            SectionHeader("Sound");
            Row("Music", 0f, 1f, () => HuntSettings.Music, v => HuntSettings.Music = v, Pct);
            Row("Weapons", 0f, 1f, () => HuntSettings.Weapons, v => HuntSettings.Weapons = v, Pct);
            Row("Monsters", 0f, 1f, () => HuntSettings.Monsters, v => HuntSettings.Monsters = v, Pct);
            Row("Voice", 0f, 1f, () => HuntSettings.Voice, v => HuntSettings.Voice = v, Pct);
            Row("Ambience", 0f, 1f, () => HuntSettings.Ambience, v => HuntSettings.Ambience = v, Pct);
            SectionHeader("Outlines");
            Row("Outlines", 0f, 1f, () => HuntSettings.OutlinesOn ? 1f : 0f, v => HuntSettings.OutlinesOn = v > 0.5f, v => v > 0.5f ? "on" : "off", true);
            Row("Colorblind safe", 0f, 1f, () => HuntSettings.ColorblindSafe ? 1f : 0f, v =>
            {
                bool on = v > 0.5f;
                if (on && !HuntSettings.ColorblindSafe) HuntSettings.UseSafeDefaults();
                HuntSettings.ColorblindSafe = on;
            }, v => v > 0.5f ? "on" : "off", true);
            Row("Monsters", 0f, 1f, () => HuntSettings.MonsterHue, v => HuntSettings.MonsterHue = v, v => "", false, () => HuntSettings.ColorFor(OutlineCategory.Monster));
            Row("Loot", 0f, 1f, () => HuntSettings.LootHue, v => HuntSettings.LootHue = v, v => "", false, () => HuntSettings.ColorFor(OutlineCategory.Loot));
            Row("Shrines", 0f, 1f, () => HuntSettings.ShrineHue, v => HuntSettings.ShrineHue = v, v => "", false, () => HuntSettings.ColorFor(OutlineCategory.Shrine));
        }

        static string Pct(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

        RectTransform Column(RectTransform parent, Vector2 pos)
        {
            var go = new GameObject("Column", typeof(RectTransform));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(500f, 640f);
            r.anchoredPosition = pos + new Vector2(0f, -20f);
            return r;
        }

        float NextY() { return 300f - 44f * rowIndex++; }

        void SectionHeader(string text)
        {
            var t = Label(column, text, new Vector2(0f, NextY()), 26, TextAnchor.MiddleLeft, new Vector2(500f, 40f));
            t.fontStyle = FontStyle.Italic;
            t.color = new Color(inkColor.r * 0.8f, inkColor.g * 0.6f, inkColor.b * 0.5f);
        }

        void Row(string name, float min, float max, Func<float> get, Action<float> set, Func<float, string> show,
                 bool whole = false, Func<Color> swatch = null)
        {
            float y = NextY();
            Label(column, name, new Vector2(-140f, y), 24, TextAnchor.MiddleLeft, new Vector2(200f, 40f));

            var sgo = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sgo.name = name + " Slider";
            var srt = sgo.GetComponent<RectTransform>();
            srt.SetParent(column, false);
            srt.sizeDelta = new Vector2(190f, 24f);
            srt.anchoredPosition = new Vector2(90f, y);
            var slider = sgo.GetComponent<Slider>();
            foreach (var img in sgo.GetComponentsInChildren<Image>()) img.color = inkColor * 0.55f;
            if (slider.fillRect != null) slider.fillRect.GetComponent<Image>().color = barColor;
            if (slider.handleRect != null) slider.handleRect.GetComponent<Image>().color = inkColor;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.SetValueWithoutNotify(get());

            var value = Label(column, show(get()), new Vector2(225f, y), 22, TextAnchor.MiddleRight, new Vector2(70f, 40f));
            Image chip = null;
            if (swatch != null)
            {
                var cgo = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
                var crt = cgo.GetComponent<RectTransform>();
                crt.SetParent(column, false);
                crt.sizeDelta = new Vector2(34f, 22f);
                crt.anchoredPosition = new Vector2(225f, y);
                chip = cgo.GetComponent<Image>();
                chip.color = swatch();
            }

            refreshers.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                value.text = show(get());
                if (chip != null) chip.color = swatch();
            });

            slider.onValueChanged.AddListener(v =>
            {
                set(v);
                ApplyAll();
                foreach (var r in refreshers) r();
            });
        }

        Text Label(RectTransform parent, string text, Vector2 pos, int size, TextAnchor anchor, Vector2 box)
        {
            var go = new GameObject("Label " + text, typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = box;
            r.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = inkColor;
            t.raycastTarget = false;
            return t;
        }
    }
}
