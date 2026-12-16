using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Ties Wyatt's Player.health (30) to the rosary (Res.Health, 10 beads) both ways,
    /// and replaces Player.Die() (instant scene reload) with the death screen.
    /// Put it on the same object as Player.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class PlayerHealthBridge : MonoBehaviour
    {
        public Player player;
        public Feedback fxHurt;

        ResourceManager rm;
        float lastHp;
        int lastBeads;
        bool ready;

        void Start()
        {
            if (player == null) player = GetComponent<Player>();
            if (player == null) player = FindFirstObjectByType<Player>();
            rm = ResourceManager.Find();
            if (player == null || rm == null) { Debug.LogWarning("PlayerHealthBridge: needs a Player and a ResourceManager.", this); enabled = false; return; }

            // Player.Update would reload the scene at 0 health. Mobs can still call TakeDamage on it.
            player.enabled = false;
            player.health = Mathf.Max(1f, rm.Get(Res.Health) / (float)Mathf.Max(1, rm.Max(Res.Health)) * player.maxHealth);
            lastHp = player.health;
            lastBeads = rm.Get(Res.Health);
            ready = true;
        }

        void Update()
        {
            if (!ready || DeathScreen.Busy) return;
            int maxBeads = Mathf.Max(1, rm.Max(Res.Health));

            // Mob hit the Player: show it on the rosary.
            if (!Mathf.Approximately(player.health, lastHp))
            {
                if (player.health < lastHp) Feedback.PlayIf(fxHurt);
                int beads = Mathf.Clamp(Mathf.CeilToInt(player.health / player.maxHealth * maxBeads - 0.001f), 0, maxBeads);
                rm.Set(Res.Health, beads);
                lastHp = player.health;
                lastBeads = rm.Get(Res.Health);
            }

            // Something of Steven's changed the rosary (thorns, healing, respawn): copy it to the Player.
            int now = rm.Get(Res.Health);
            if (now != lastBeads)
            {
                player.health = now / (float)maxBeads * player.maxHealth;
                lastHp = player.health;
                lastBeads = now;
            }

            if (now <= 0 || player.health <= 0f) DeathScreen.Die(DeathKind.Slain);
        }
    }
}
