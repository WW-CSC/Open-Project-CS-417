using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 5f;

    void Start() => Destroy(gameObject, lifetime);

    void OnCollisionEnter(Collision collision)
    {
        Animal animal = collision.collider.GetComponentInParent<Animal>();
        if (animal != null) animal.TakeDamage(damage);
        Destroy(gameObject);
    }
}
