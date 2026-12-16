using UnityEngine;
using UnityEngine.SceneManagement;

namespace Venatio
{
    /// <summary>
    /// Plain methods for UnityEvents (Shrine "On Shrine Activated", Holy Well "On Well Restored",
    /// the tutorial beats, door triggers). UnityEvents cannot pass the Res enum, so these wrap it.
    /// </summary>
    public class BlessedArmsBridge : MonoBehaviour
    {
        ResourceManager RM => ResourceManager.Find();

        public void GiveSpareCharger(int n) { if (RM != null) RM.Add(Res.SpareChargers, n); }
        public void GiveBlessedCharger(int n) { if (RM != null) RM.Add(Res.BlessedChargers, n); }
        public void GiveHolyWater(int n) { if (RM != null) RM.Add(Res.HolyWater, n); }
        public void GiveSalt(int n) { if (RM != null) RM.Add(Res.Salt, n); }
        public void GiveFides(int n) { if (RM != null) RM.Add(Res.Fides, n); }
        /// <summary>Tops blessed chargers up to n (a shrine prayed at twice does not give twice).</summary>
        public void RefillBlessedTo(int n) { if (RM != null && RM.Get(Res.BlessedChargers) < n) RM.Set(Res.BlessedChargers, n); }
        public void RefillSpareTo(int n) { if (RM != null && RM.Get(Res.SpareChargers) < n) RM.Set(Res.SpareChargers, n); }
        public void HealFull() { if (RM != null) RM.Set(Res.Health, RM.Max(Res.Health)); }
        public void EmptyChargers() { if (RM != null) { RM.Set(Res.SpareChargers, 0); RM.Set(Res.BlessedChargers, 0); } }

        public void CompleteThreshold(string id) { ThresholdManager.Complete(id); }
        public void LoadScene(string sceneName) { SceneManager.LoadScene(sceneName); }
        public void Show(GameObject go) { if (go != null) go.SetActive(true); }
        public void Hide(GameObject go) { if (go != null) go.SetActive(false); }
    }
}
