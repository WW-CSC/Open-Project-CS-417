using UnityEngine;
using UnityEngine.Events;

namespace Venatio
{
    public enum WellState { Unconsecrated, Consecrated, Desecrated }

    /// <summary>
    /// Steven's stand-in for Wyatt's Holy Well (swap in his prefab later and keep this logic).
    /// Pour salt in → the consecrating recipe (Salt → Holy Water) and the well is consecrated.
    /// Crank the windlass → the bucket comes up; from a desecrated well the water comes up black.
    /// </summary>
    public class HolyWell : MonoBehaviour
    {
        public WellState state = WellState.Unconsecrated;
        public CraftStation consecrateRecipe;
        public TiltVerb windlass;
        public Transform bucket;
        public float bucketRise = 0.25f;
        public Renderer waterRenderer;
        public Renderer bucketWaterRenderer;

        public Feedback fxSaltHiss;
        public Feedback fxWindlass;
        public Feedback errBlackWater;
        [Tooltip("Raised once when salt consecrates the well (KitLinker shows the reconsecration screen).")]
        public UnityEvent onConsecrated = new UnityEvent();

        public bool Consecrated => state == WellState.Consecrated;

        Vector3 bucketStart;
        int turns;

        void OnEnable() { if (windlass != null) windlass.Tilted += OnCrank; }
        void OnDisable() { if (windlass != null) windlass.Tilted -= OnCrank; }

        void Start()
        {
            if (bucket != null) bucketStart = bucket.localPosition;
            Look();
        }

        public void AddSalt()
        {
            if (Consecrated) { Feedback.PlayIf(fxSaltHiss); return; }
            if (consecrateRecipe != null && !consecrateRecipe.TryCraft())
            {
                // The flask is already full: the salt still consecrates the well.
                var rm = ResourceManager.Find();
                if (!consecrateRecipe.LastFailWasFull || rm == null || !rm.TrySpend(Res.Salt, 1)) return;
            }
            state = WellState.Consecrated;
            Feedback.PlayIf(fxSaltHiss);
            Look();
            onConsecrated.Invoke();
        }

        public void Desecrate()
        {
            state = WellState.Desecrated;
            Look();
        }

        void OnCrank()
        {
            Feedback.PlayIf(fxWindlass);
            turns = (turns + 1) % 4;
            if (bucket != null) bucket.localPosition = bucketStart + Vector3.up * bucketRise * turns;
            if (state == WellState.Desecrated && turns > 0) Feedback.PlayIf(errBlackWater);
            Look();
        }

        void Look()
        {
            Color c = state == WellState.Consecrated ? new Color(0.55f, 0.7f, 0.75f)
                    : state == WellState.Desecrated ? new Color(0.03f, 0.02f, 0.02f)
                    : new Color(0.2f, 0.3f, 0.3f);
            if (waterRenderer != null) waterRenderer.material.color = c;
            if (bucketWaterRenderer != null) bucketWaterRenderer.material.color = c;
            if (waterRenderer != null)
            {
                var m = waterRenderer.material;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Consecrated ? new Color(0.5f, 0.45f, 0.2f) : Color.black);
            }
        }
    }
}
