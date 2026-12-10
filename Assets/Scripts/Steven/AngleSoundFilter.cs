using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Angle-dependent Sound Filtering: a monster behind the player sounds muffled and a little
    /// quieter, one in front sounds clear, so the player can find it by ear in the fog.
    /// Put it next to the monster's AudioSource.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AngleSoundFilter : MonoBehaviour
    {
        public float frontCutoff = 22000f;
        public float behindCutoff = 900f;
        [Range(0f, 1f)] public float behindVolume = 0.6f;
        [Tooltip("Used only if the AudioSource has no clip: a looping placeholder moan.")]
        public Tone placeholder = Tone.Moan;

        AudioSource src;
        AudioLowPassFilter lowPass;
        Transform head;
        float baseVolume;

        void Awake()
        {
            src = GetComponent<AudioSource>();
            lowPass = GetComponent<AudioLowPassFilter>();
            if (lowPass == null) lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            if (src.clip == null && placeholder != Tone.None)
            {
                src.clip = Feedback.ToneClip(placeholder);
                src.loop = true;
                src.spatialBlend = 1f;
                src.playOnAwake = true;
            }
            baseVolume = src.volume;
        }

        void Start()
        {
            if (src.clip != null && !src.isPlaying && src.playOnAwake) src.Play();
        }

        void Update()
        {
            if (head == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                head = cam.transform;
            }
            Vector3 to = transform.position - head.position;
            to.y = 0f;
            Vector3 fwd = head.forward;
            fwd.y = 0f;
            float front = to.sqrMagnitude < 0.0001f || fwd.sqrMagnitude < 0.0001f
                ? 1f
                : (Vector3.Dot(fwd.normalized, to.normalized) + 1f) * 0.5f; // 1 ahead, 0 behind
            lowPass.cutoffFrequency = Mathf.Lerp(behindCutoff, frontCutoff, front * front);
            src.volume = baseVolume * Mathf.Lerp(behindVolume, 1f, front);
        }
    }
}
