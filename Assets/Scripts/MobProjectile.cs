using UnityEngine;

public class MobProjectile : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 5f;

    void Start() => Destroy(gameObject, lifetime);

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<Mob>() != null) return;
        if (collision.collider.GetComponentInParent<MobProjectile>() != null) return;
        Player player = collision.collider.GetComponentInParent<Player>();
        if (player != null)
        {
            player.TakeDamage(damage);
        }

        Destroy(gameObject);
    }
}
