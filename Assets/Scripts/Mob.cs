using UnityEngine;
using UnityEngine.AI;

public class Mob : MonoBehaviour
{
    public float maxHealth = 30f;
    public float health;
    public float speed = 1.5f;
    public float damage = 5f;
    public float attackInterval = 2f;
    public float attackCooldown;
    public float distanceToTarget;


    [Header("References")]
    public Transform target;
    private NavMeshAgent agent;
    public float attackRange = 2f;

    [Header("Animation")]
    public Animator animator;
    public float animationBlend = 4f;

    Vector3 healthBarFullScale;
    bool dead;
    float vert;

    void Start()
    {
        health = maxHealth;
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
    }

    protected virtual void Update()
    {
        if (target != null)
        {
            agent.SetDestination(target.position);
        }
        if (dead) return;
        bool moving = false;
        Vector3 toGoal = transform.position - target.position;
        distanceToTarget = toGoal.magnitude;

        if (distanceToTarget > 0.01f)
            {
                if (distanceToTarget <= attackRange)
                {
                    TryAttack();
                }
            }


        Animate(moving);
    }
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    void Animate(bool moving)
    {
        if (animator == null) return;
        vert = Mathf.MoveTowards(vert, moving ? 1f : 0f, animationBlend * Time.deltaTime);
        animator.SetFloat("Vert", vert);
        animator.SetFloat("State", 0f);
    }

    void TryAttack()
    {
        attackCooldown -= Time.deltaTime;
        if (attackCooldown <= 0f)
        {
            if (target.TryGetComponent<Player>(out var player))
            {
                player.TakeDamage(damage);
            }
            attackCooldown = attackInterval;
        }
    }

    public void TakeDamage(float amount)
    {
        if (dead) return;
        health -= amount;
        if (health <= 0f) Die();
    }

    void Die()
    {
        dead = true;
        Destroy(gameObject);
    }

}
