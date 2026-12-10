using UnityEngine;

namespace Venatio
{
    /// <summary>Pouring salt: tip the pouch over a well and the well is consecrated.</summary>
    public class SaltPouch : MonoBehaviour
    {
        public TiltVerb pour;
        public Transform mouth;
        public float reach = 0.6f;
        public ParticleSystem saltStream;

        void OnEnable() { if (pour != null) pour.Tilted += OnPour; }
        void OnDisable() { if (pour != null) pour.Tilted -= OnPour; }

        void OnPour()
        {
            Vector3 p = mouth != null ? mouth.position : transform.position;
            if (saltStream != null) saltStream.Play();
            var rm = ResourceManager.Find();
            if (rm != null && rm.Get(Res.Salt) <= 0) return;
            foreach (var hit in Physics.OverlapSphere(p, reach, ~0, QueryTriggerInteraction.Collide))
            {
                var well = hit.GetComponentInParent<HolyWell>();
                if (well != null) { well.AddSalt(); return; }
            }
        }
    }
}
