using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Lets Justin's miracles reach the Father. Heal adds to Wyatt's Player.health (the rosary follows
    /// through PlayerHealthBridge) and spends Fides from the ResourceManager.
    /// Added to the XR Origin by PsalterBridge; put it there by hand only if you want to change the numbers.
    /// </summary>
    public class PlayerMiracleReceiver : MonoBehaviour, IMiracleHealth, IMiracleFides
    {
        [Tooltip("One point of Justin's Fides cost = this many Fides in the ResourceManager.")]
        public float fidesPerPoint = 1f;

        Player player;

        void Awake()
        {
            player = GetComponent<Player>();
            var t = TargetFor(gameObject);
            t.isPlayer = true;
            if (string.IsNullOrEmpty(t.targetId)) t.targetId = "Player";
        }

        /// <summary>
        /// The object's MiracleTarget, made if missing. Justin's MiracleTarget lists the receivers on its
        /// object once when it wakes, so one that was already there is told to look again.
        /// </summary>
        public static MiracleTarget TargetFor(GameObject go)
        {
            var t = go.GetComponent<MiracleTarget>();
            if (t == null) return go.AddComponent<MiracleTarget>();
            var f = typeof(MiracleTarget).GetField("localReceivers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (f != null) f.SetValue(t, null);
            return t;
        }

        public void ApplyHealthDelta(float delta)
        {
            if (player == null) player = FindAnyObjectByType<Player>();
            if (player != null)
            {
                player.health = Mathf.Clamp(player.health + delta, 0f, player.maxHealth);
                return;
            }
            var rm = ResourceManager.Find();
            if (rm != null) rm.Add(Res.Health, Mathf.RoundToInt(delta / 10f));
        }

        public bool TrySpendFides(float amount)
        {
            int cost = Mathf.CeilToInt(amount * fidesPerPoint - 0.001f);
            if (cost <= 0) return true;
            var rm = ResourceManager.Find();
            return rm != null && rm.TrySpend(Res.Fides, cost);
        }
    }
}
