using UnityEngine;

namespace Venatio
{
    /// <summary>Touch it with your hand to pick it up (loose shot, salt, a burned charm's Fides).</summary>
    [RequireComponent(typeof(HitboxVerb))]
    public class ResourcePickup : MonoBehaviour
    {
        public Res resource = Res.LooseShot;
        public int amount = 1;

        HitboxVerb zone;

        void Awake() { zone = GetComponent<HitboxVerb>(); }
        void OnEnable() { zone.Hit += OnTouched; }
        void OnDisable() { zone.Hit -= OnTouched; }

        void OnTouched(GameObject hand)
        {
            var rm = ResourceManager.Find();
            if (rm == null || rm.IsFull(resource)) return;
            rm.Add(resource, amount);
            Destroy(gameObject, 0.05f);
        }
    }
}
