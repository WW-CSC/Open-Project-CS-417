using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class RangedBoss: Mob
{
    [Header("Distance Settings")]
    public float idealMinDistance = 8f;    // Retreat if player gets closer than this
    public float idealMaxDistance = 14f;   // Chase if player gets farther than this
    public float rotationSpeed = 6f;

    [Header("Ranged Attack")]
    public GameObject projectilePrefab;    // Drag your projectile prefab here
    public Transform firePoint;            // Empty child object at the boss's hand/staff/mouth
    public float projectileSpeed = 15f;

    private NavMeshAgent bossAgent;
    private float nextAttackTime = 0f;

    void Awake()
    {
        bossAgent = GetComponent<NavMeshAgent>();
    }

    // Overrides Mob's melee behavior while keeping all Mob properties/health/target
    protected override void Update()
    {
        if (target == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, target.position);

        HandleMovement(distanceToPlayer);
        FaceTarget();
        HandleRangedAttack(distanceToPlayer);
    }

    void HandleMovement(float distance)
    {
        if (distance < idealMinDistance)
        {
            // Player is too close -> back away while staying on the Graveyard NavMesh
            Debug.Log("to close");
            Vector3 directionAway = (transform.position - target.position).normalized;
            Vector3 retreatTarget = transform.position + directionAway * (idealMinDistance - distance + 2f);

            if (NavMesh.SamplePosition(retreatTarget, out NavMeshHit hit, 4f, bossAgent.areaMask))
            {
                bossAgent.isStopped = false;
                bossAgent.SetDestination(hit.position);
            }
        }
        else if (distance > idealMaxDistance)
        {
            // Player is too far -> move closer until inside ideal range
            Debug.Log("ToFar");
            bossAgent.isStopped = false;
            bossAgent.SetDestination(target.position);
        }
        else
        {
            // Inside ideal range -> stop moving and fire
            Debug.Log("in range");
            bossAgent.isStopped = true;
        }
    }

    void FaceTarget()
    {
        Vector3 direction = (target.position - transform.position).normalized;
        direction.y = 0f; // Keep boss upright on the ground plane

        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
        }
    }

    void HandleRangedAttack(float distance)
    {
        if (distance <= idealMaxDistance + 1f && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            ShootProjectile();
        }
    }

    void ShootProjectile()
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;

        // Aim at player chest/head height for XR
        Vector3 aimPoint = target.position + Vector3.up * 1.2f;
        Vector3 shootDirection = (aimPoint - spawnPos).normalized;

        GameObject proj = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(shootDirection));

        // Prevent the projectile from colliding with the boss that fired it
        if (TryGetComponent<Collider>(out Collider bossCol) && proj.TryGetComponent<Collider>(out Collider projCol))
        {
            Physics.IgnoreCollision(bossCol, projCol);
        }

        if (proj.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = shootDirection * projectileSpeed; // Change to rb.velocity if using Unity 2022 or older
        }

        Debug.Log("shot fireball");
    }
}