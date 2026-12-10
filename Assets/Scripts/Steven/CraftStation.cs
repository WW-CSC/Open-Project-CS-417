using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Venatio
{
    [Serializable]
    public class Cost
    {
        public Res res;
        public int amount = 1;
    }

    /// <summary>
    /// Crafting Content: one recipe. Inputs are spent and outputs added only if every input is
    /// there and no output is already full. A full output is a failure (the bottle will not empty).
    /// </summary>
    public class CraftStation : MonoBehaviour
    {
        public string recipeName = "Recipe";
        public List<Cost> inputs = new List<Cost>();
        public List<Cost> outputs = new List<Cost>();
        public Feedback successFx;
        public Feedback failFx;
        public UnityEvent onCrafted = new UnityEvent();
        public UnityEvent onFailed = new UnityEvent();

        public bool LastFailWasFull { get; private set; }

        public bool TryCraft()
        {
            LastFailWasFull = false;
            var rm = ResourceManager.Find();
            if (rm == null) { Debug.LogWarning("No ResourceManager in the scene."); return false; }

            foreach (var c in inputs)
                if (!rm.Has(c.res, c.amount)) return Fail();
            foreach (var c in outputs)
                if (rm.IsFull(c.res)) { LastFailWasFull = true; return Fail(); }

            foreach (var c in inputs) rm.TrySpend(c.res, c.amount);
            foreach (var c in outputs) rm.Add(c.res, c.amount);

            Feedback.PlayIf(successFx);
            onCrafted.Invoke();
            return true;
        }

        /// <summary>For UnityEvents.</summary>
        public void Craft() { TryCraft(); }

        bool Fail()
        {
            Feedback.PlayIf(failFx);
            onFailed.Invoke();
            return false;
        }
    }
}
