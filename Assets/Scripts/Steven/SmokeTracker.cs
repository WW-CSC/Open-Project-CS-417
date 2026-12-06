using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    /// <summary>Particle emission rate tracking: the barrel smokes thicker the faster Loaded Rounds are spent.</summary>
    public class SmokeTracker : MonoBehaviour
    {
        public ParticleSystem smoke;
        public float baseRate = 0f;
        public float perShot = 8f;
        [Tooltip("Shots older than this many seconds stop counting.")]
        public float window = 5f;

        readonly List<float> shots = new List<float>();

        public int RecentShots => shots.Count;

        public void RegisterShot() { shots.Add(Time.time); }

        void Update()
        {
            if (smoke == null) return;
            shots.RemoveAll(s => Time.time - s > window);
            var em = smoke.emission;
            em.rateOverTime = baseRate + perShot * shots.Count;
            if (!smoke.isPlaying) smoke.Play();
        }
    }
}
