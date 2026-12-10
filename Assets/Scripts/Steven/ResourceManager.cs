using System;
using System.Collections.Generic;
using UnityEngine;

namespace Venatio
{
    public enum Res { Health, LoadedRounds, SpareChargers, BlessedChargers, HolyWater, Salt, LooseShot, Fides }

    [Serializable]
    public class ResourceSlot
    {
        public Res type;
        public int value;
        public int max = 10;
    }

    /// <summary>
    /// Resource Content (8 resources). One per scene. Everyone reads and spends through it:
    /// Wyatt's loot calls Add, Justin's prayers call TrySpend(Res.Fides, n).
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }

        public List<ResourceSlot> slots = new List<ResourceSlot>();

        /// <summary>Raised with (resource, new value, max).</summary>
        public event Action<Res, int, int> Changed;

        public static ResourceManager Find()
        {
            if (Instance == null) Instance = FindAnyObjectByType<ResourceManager>();
            return Instance;
        }

        void Reset() { FillDefaults(); }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (slots.Count == 0) FillDefaults();
        }

        void Start()
        {
            foreach (var s in slots) Changed?.Invoke(s.type, s.value, s.max);
        }

        [ContextMenu("Fill defaults")]
        public void FillDefaults()
        {
            slots = new List<ResourceSlot>
            {
                Slot(Res.Health, 10, 10),
                Slot(Res.LoadedRounds, 0, 10),
                Slot(Res.SpareChargers, 3, 6),
                Slot(Res.BlessedChargers, 0, 6),
                Slot(Res.HolyWater, 5, 10),
                Slot(Res.Salt, 3, 5),
                Slot(Res.LooseShot, 0, 30),
                Slot(Res.Fides, 0, 10),
            };
        }

        static ResourceSlot Slot(Res r, int v, int m) { return new ResourceSlot { type = r, value = v, max = m }; }

        ResourceSlot Get_(Res r)
        {
            foreach (var s in slots) if (s.type == r) return s;
            var n = Slot(r, 0, 10);
            slots.Add(n);
            return n;
        }

        public int Get(Res r) { return Get_(r).value; }
        public int Max(Res r) { return Get_(r).max; }
        public bool Has(Res r, int n) { return Get(r) >= n; }
        public bool IsFull(Res r) { return Get(r) >= Max(r); }

        public void Set(Res r, int v)
        {
            var s = Get_(r);
            s.value = Mathf.Clamp(v, 0, s.max);
            Changed?.Invoke(r, s.value, s.max);
        }

        public void Add(Res r, int n) 
        {   
            Set(r, Get(r) + n); 
            }

        public bool TrySpend(Res r, int n)
        {
            if (!Has(r, n)) return false;
            Set(r, Get(r) - n);
            return true;
        }

        // Single-argument helpers so UnityEvents in the Inspector can call them.
        public void HurtPlayer(int n) { Add(Res.Health, -n); }
        public void GiveFides(int n) { Add(Res.Fides, n); }
        public void GiveLooseShot(int n) { Add(Res.LooseShot, n); }
        public void GiveSalt(int n) { Add(Res.Salt, n); }
    }
}
