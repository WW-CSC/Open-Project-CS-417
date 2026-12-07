using UnityEngine;

public class Player : MonoBehaviour
{
    public float maxHealth = 30f;
    public float health;
    void Start()
    {
        health = maxHealth;
    }

    // Update is called once per frame
    void Update()
    {
        if(health <= 0)
        {
            Die();
        }
    }
    public void TakeDamage(float damage)
    {
        health -= damage;
    }

    public void Die()
    {

    }
}
