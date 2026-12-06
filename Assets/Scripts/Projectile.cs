using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 5f;

    void Start() => Destroy(gameObject, lifetime);

    void OnCollisionEnter(Collision collision)
    {
        Mob mob = collision.collider.GetComponentInParent<Mob>();
        if (mob != null) mob.TakeDamage(damage);
        Destroy(gameObject);
    }
}
