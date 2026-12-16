using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Venatio
{
    public enum Tone { None, Click, Thud, Bell, Hiss, Creak, Clang, Pour, Shot, Roll, Chime, Moan, Splash }

    /// <summary>
    /// One confirmation or one error. Play() sounds it where this object is (spatialized), bursts its
    /// particles, kicks its ease, fires its animator trigger, and says the Father's line if it has one.
    /// With no clip assigned it synthesizes a placeholder tone so everything is audible on day one.
    /// Drop real CC0 recordings into Clips later.
    /// </summary>
    public class Feedback : MonoBehaviour
    {
        public string label = "Feedback";

        [Header("Sound (spatialized)")]
        public AudioClip[] clips;
        public Tone fallbackTone = Tone.Click;
        [Range(0f, 1f)] public float volume = 0.8f;
        public Vector2 pitch = new Vector2(0.95f, 1.05f);
        public AudioMixerGroup output;
        [Tooltip("Which mixer group this belongs in (Weapons, Monsters, Voice, Music, Ambience).")]
        public string mixerGroup = "Weapons";

        [Header("The Father's line (errors only)")]
        public AudioClip voiceLine;
        [Tooltip("What the line says, for the team. Never shown on screen.")]
        public string voiceScript;
        public AudioMixerGroup voiceOutput;
        public float voiceCooldown = 20f;

        [Header("Other modalities")]
        public ParticleSystem particles;
        public EasePunch ease;
        public Animator animator;
        public string animatorTrigger = "";
        public Light flash;
        public float flashTime = 0.08f;

        public float cooldown = 0.05f;

        float nextPlay;
        float nextVoice;

        [Tooltip("Log every play to the Console (slow on the headset; on only while debugging).")]
        public static bool logPlays = false;

        public static void PlayIf(Feedback f)
        {
            if (f != null) f.Play();
        }

        public void PlayAt(Vector3 position)
        {
            transform.position = position;
            Play();
        }

        public void Play()
        {
            if (Time.time < nextPlay) return;
            nextPlay = Time.time + cooldown;
            if (logPlays) Debug.Log("Feedback played: " + name, this);

            AudioClip clip = (clips != null && clips.Length > 0) ? clips[Random.Range(0, clips.Length)] : ToneClip(fallbackTone);
            if (clip != null) OneShot(clip, transform.position, volume, Random.Range(pitch.x, pitch.y), output, 1f);

            if (voiceLine != null && Time.time >= nextVoice)
            {
                nextVoice = Time.time + voiceCooldown;
                Vector3 head = Camera.main != null ? Camera.main.transform.position : transform.position;
                OneShot(voiceLine, head, 1f, 1f, voiceOutput, 0f);
            }

            if (particles != null) { particles.Clear(true); particles.Play(true); }
            if (ease != null) ease.Play();
            if (animator != null && !string.IsNullOrEmpty(animatorTrigger)) animator.SetTrigger(animatorTrigger);
            if (flash != null && isActiveAndEnabled) StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            flash.enabled = true;
            yield return new WaitForSeconds(flashTime);
            flash.enabled = false;
        }

        public static AudioSource OneShot(AudioClip clip, Vector3 pos, float vol, float pit, AudioMixerGroup group, float spatialBlend)
        {
            var go = new GameObject("Sound " + clip.name);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = vol;
            src.pitch = pit;
            src.spatialBlend = spatialBlend;
            src.outputAudioMixerGroup = group;
            src.minDistance = 0.5f;
            src.maxDistance = 40f;
            src.dopplerLevel = 0f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pit) + 0.2f);
            return src;
        }

        // ---------- placeholder tones (synthesized, not recordings) ----------

        static readonly Dictionary<Tone, AudioClip> cache = new Dictionary<Tone, AudioClip>();
        const int Rate = 44100;

        public static AudioClip ToneClip(Tone t)
        {
            if (t == Tone.None) return null;
            if (cache.TryGetValue(t, out var c) && c != null) return c;
            c = Synth(t);
            cache[t] = c;
            return c;
        }

        static AudioClip Synth(Tone t)
        {
            float len;
            switch (t)
            {
                case Tone.Click: len = 0.06f; break;
                case Tone.Thud: len = 0.25f; break;
                case Tone.Bell: len = 1.8f; break;
                case Tone.Hiss: len = 0.8f; break;
                case Tone.Creak: len = 0.6f; break;
                case Tone.Clang: len = 0.35f; break;
                case Tone.Pour: len = 0.9f; break;
                case Tone.Shot: len = 0.9f; break;
                case Tone.Roll: len = 0.45f; break;
                case Tone.Chime: len = 1.0f; break;
                case Tone.Moan: len = 2.5f; break;
                default: len = 0.4f; break;
            }
            int n = Mathf.CeilToInt(len * Rate);
            var d = new float[n];
            var rng = new System.Random((int)t * 7919);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)Rate;
                float u = s / len;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float v = 0f;
                switch (t)
                {
                    case Tone.Click:
                        v = (noise * 0.6f + Mathf.Sin(2f * Mathf.PI * 2600f * s) * 0.5f) * Mathf.Exp(-s * 120f);
                        break;
                    case Tone.Thud:
                        lp += (noise - lp) * 0.05f;
                        v = (Mathf.Sin(2f * Mathf.PI * (90f - 40f * u) * s) * 0.9f + lp * 1.5f) * Mathf.Exp(-s * 18f);
                        break;
                    case Tone.Bell:
                        v = (Mathf.Sin(2f * Mathf.PI * 523f * s) + 0.6f * Mathf.Sin(2f * Mathf.PI * 523f * 2.76f * s)
                             + 0.35f * Mathf.Sin(2f * Mathf.PI * 523f * 5.40f * s) + 0.2f * Mathf.Sin(2f * Mathf.PI * 523f * 8.93f * s))
                            * Mathf.Exp(-s * 2.2f) * 0.4f;
                        break;
                    case Tone.Hiss:
                        lp += (noise - lp) * 0.6f;
                        v = (noise - lp) * Mathf.Sin(Mathf.PI * u) * 0.5f;
                        break;
                    case Tone.Creak:
                    {
                        float f = 140f + 50f * Mathf.Sin(2f * Mathf.PI * 3f * s) + 20f * noise;
                        float saw = 2f * ((s * f) % 1f) - 1f;
                        lp += (saw - lp) * 0.2f;
                        v = lp * Mathf.Sin(Mathf.PI * u) * 0.7f;
                        break;
                    }
                    case Tone.Clang:
                        v = (Mathf.Sin(2f * Mathf.PI * 310f * s) + 0.7f * Mathf.Sin(2f * Mathf.PI * 456f * s) + 0.5f * Mathf.Sin(2f * Mathf.PI * 648f * s))
                            * Mathf.Exp(-s * 16f) * 0.35f + noise * Mathf.Exp(-s * 80f) * 0.3f;
                        break;
                    case Tone.Pour:
                        lp += (noise - lp) * 0.08f;
                        v = lp * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 11f * s)) * Mathf.Sin(Mathf.PI * u) * 2.5f;
                        break;
                    case Tone.Shot:
                        lp += (noise - lp) * 0.15f;
                        lp2 += (noise - lp2) * 0.02f;
                        v = noise * Mathf.Exp(-s * 60f) * 0.9f + lp * Mathf.Exp(-s * 9f) * 1.2f + lp2 * Mathf.Exp(-s * 3f) * 2.5f;
                        break;
                    case Tone.Roll:
                    {
                        float tick = (s * 38f) % 1f;
                        v = noise * Mathf.Exp(-tick * 25f) * (1f - u) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1800f * s) * Mathf.Exp(-tick * 40f) * 0.2f;
                        break;
                    }
                    case Tone.Chime:
                        v = (Mathf.Sin(2f * Mathf.PI * (880f + 220f * u) * s) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1320f * s))
                            * Mathf.Sin(Mathf.PI * u) * 0.3f;
                        break;
                    case Tone.Moan:
                    {
                        float f = 95f + 12f * Mathf.Sin(2f * Mathf.PI * 0.7f * s);
                        float saw = 2f * ((s * f) % 1f) - 1f;
                        lp += (saw - lp) * 0.05f;
                        lp2 += (lp - lp2) * 0.3f;
                        v = lp2 * Mathf.Sin(Mathf.PI * u) * 1.4f;
                        break;
                    }
                    case Tone.Splash:
                        lp += (noise - lp) * 0.3f;
                        v = lp * Mathf.Exp(-s * 10f) * 1.2f;
                        break;
                }
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var clip = AudioClip.Create("Tone " + t, n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
