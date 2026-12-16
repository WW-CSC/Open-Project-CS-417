using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Mob : MonoBehaviour, Venatio.IHittable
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
    [Tooltip("Seconds between path updates while chasing (also re-paths at once if the target moves half a metre).")]
    public float repathInterval = 0.2f;
    float nextRepath;
    Vector3 lastGoal = new Vector3(float.MaxValue, 0f, 0f);

    [Header("Patrol Settings")]
    public Transform[] waypoints;
    public float waypointThreshold = 0.5f;
    private int currentWaypointIndex = 0;
    private bool isPatrolling = false;

    [Header("Animation")]
    public Animator animator;
    public float animationBlend = 4f;

    Vector3 healthBarFullScale;
    bool dead;
    float vert;

    public Renderer body;
    Color baseColor;
    Coroutine flashing;

    void Start()
    {
        health = maxHealth;
        if (body == null) body = GetComponentInChildren<Renderer>();
        if (body != null) baseColor = body.material.color;
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5.0f, agent.areaMask))
            {
                agent.Warp(hit.position);
            }
            else
            {
                Debug.LogWarning($"{name} is NOT on a baked NavMesh! Check your NavMesh bake and Agent Area Mask.", this);
                return;
            }
        }
        if (waypoints != null && waypoints.Length > 0 && target == null)
        {
            StartPatrol(waypoints);
        }
    }

    protected virtual void Update()
    {
        if (dead || !agent.isOnNavMesh) return;
        bool moving = false;
        if (isPatrolling)
        {
            UpdatePatrol();
            Animate(moving);
            return;
        }
        if (target == null)
        {
            Animate(moving);
            return;
        }
        // Re-path a few times a second, or when the target has moved, instead of every frame.
        if (Time.time >= nextRepath || (target.position - lastGoal).sqrMagnitude > 0.25f)
        {
            agent.SetDestination(target.position);
            lastGoal = target.position;
            nextRepath = Time.time + repathInterval;
        }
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
    private void UpdatePatrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform currentPoint = waypoints[currentWaypointIndex];
        agent.SetDestination(currentPoint.position);

        if (!agent.pathPending && agent.remainingDistance <= waypointThreshold)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }
    public void StartPatrol(Transform[] trackWaypoints)
    {
        waypoints = trackWaypoints;
        currentWaypointIndex = 0;
        isPatrolling = true;
    }
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        isPatrolling = false;
    }

    void Animate(bool moving)
    {
        if (animator == null) return;
        vert = Mathf.MoveTowards(vert, moving ? 1f : 0f, animationBlend * Time.deltaTime);
        //animator.SetFloat("Vert", vert);
        //animator.SetFloat("State", 0f);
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

	public void TakeHit(float amount, bool blessed)
        {
            if (dead) return;
            health -= amount;
            Debug.Log($"{name} took {amount} ({(blessed ? "blessed" : "plain")}), Health {health}");
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash(blessed ? new Color(1f, 0.8f, 0.2f) : new Color(0.8f, 0.1f, 0.05f)));
            if (health <= 0f) Die();
        }

        IEnumerator Flash(Color c)
        {
            if (dead || body == null) yield break;
            body.material.color = c;
            yield return new WaitForSeconds(0.12f);
            body.material.color = baseColor;
        }


    void Die()
    {
        dead = true;
        Destroy(gameObject);
    }

}
