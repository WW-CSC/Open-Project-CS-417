using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// The bandolier. Keeps one physical Charger in a loop for every SpareCharger and BlessedCharger
    /// the player owns: a pickup that adds a charger makes a new one appear in a free loop.
    /// Chargers are used up by the pistol (spent ones go dark and leave the bandolier), so the rack never removes any.
    /// Each charger needs a HolsterPin; the rack sets its holster to the loop it was put in.
    /// </summary>
    public class ChargerRack : MonoBehaviour
    {
        public Charger chargerPrefab;
        [Tooltip("Empties on the bandolier strap, one per loop. 6 matches the SpareChargers max.")]
        public Transform[] loops;
        public Feedback fxNewCharger;

        readonly Dictionary<Transform, Charger> inLoop = new Dictionary<Transform, Charger>();
        ResourceManager rm;

        void LateUpdate()
        {
            if (chargerPrefab == null || loops == null) return;
            if (rm == null) rm = ResourceManager.Find();
            if (rm == null) return;

            int wantPlain = rm.Get(Res.SpareChargers);
            int wantBlessed = rm.Get(Res.BlessedChargers);
            int havePlain = Charger.CountLive(false);
            int haveBlessed = Charger.CountLive(true);

            while (havePlain < wantPlain && Spawn(false)) havePlain++;
            while (haveBlessed < wantBlessed && Spawn(true)) haveBlessed++;
        }

        bool Spawn(bool blessed)
        {
            Transform loop = FreeLoop();
            if (loop == null) return false;   // bandolier full

            Charger c = Instantiate(chargerPrefab, loop.position, loop.rotation);
            c.physical = true;
            c.SetBlessed(blessed);
            inLoop[loop] = c;

            var pin = c.GetComponent<HolsterPin>();
            if (pin != null)
            {
                pin.holster = loop;
                pin.mustBeEquippedFirst = false;
                pin.SnapNow();
            }
            Feedback.PlayIf(fxNewCharger);
            return true;
        }

        Transform FreeLoop()
        {
            foreach (var l in loops)
            {
                if (l == null) continue;
                if (!inLoop.TryGetValue(l, out var c) || c == null || c.Spent) return l;   // a spent husk frees its loop
            }
            return null;
        }
    }
}
