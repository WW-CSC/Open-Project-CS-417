using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Carries the ResourceManager's numbers from one scene to the next (tutorial to Level 1).
    /// Put it on the same object as ResourceManager in every scene.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ResourceCarryOver : MonoBehaviour
    {
        static Dictionary<Res, int> saved;

        [Tooltip("Off in the first scene of a new game, so it always starts from the inspector values.")]
        public bool restoreOnStart = true;
        [Tooltip("Arrive in a new scene with a full rosary.")]
        public bool fullHealthOnArrive = true;

        ResourceManager rm;

        void Start()
        {
            rm = GetComponent<ResourceManager>();
            if (rm == null) rm = ResourceManager.Find();
            if (rm == null) return;
            if (!restoreOnStart) { saved = null; return; }
            if (saved == null) return;
            foreach (var kv in saved) rm.Set(kv.Key, kv.Value);
            if (fullHealthOnArrive) rm.Set(Res.Health, rm.Max(Res.Health));
        }

        void OnDestroy()
        {
            if (rm == null) return;
            saved = new Dictionary<Res, int>();
            foreach (var s in rm.slots) saved[s.type] = s.value;
        }

        public static void Forget() { saved = null; }
    }
}
