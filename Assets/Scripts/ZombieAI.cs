using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class ZombieAI : MonoBehaviour
{
    [Header("Enemy configuration")]
    public EnemyData data;

    [Header("Fallback values used if no data asset is assigned")]
    public float moveSpeed = 2f;
    public float attackRange = 1.8f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 10;
    public float attackHitDelay = 0.6f;
    public float attackDuration = 1.2f;
    public float detectionRange = 25f;

    [Header("Spitter fallback values")]
    public float spitRange = 8f;
    public int spitDamage = 12;
    public float spitCooldown = 2.5f;
    public float spitProjectileSpeed = 9f;
    public GameObject spitProjectilePrefab;
    public Transform spitSpawnPoint;

    [Header("Bullet damage")]
    public float damagePerBullet = 25f;

    private NavMeshAgent agent;
    private Animator animator;
    private Health health;
    private Transform player;
    private PlayerHealth playerHealth;
    private ZombieType zombieType = ZombieType.Walker;
    private float nextAttackTime;
    private bool isAttacking;
    private bool isDead;

    [Header("Spitter animation timing")]
    public float spitReleaseDelay = 0.48f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<Health>();

        if (data != null)
        {
            zombieType = data.zombieType;
            moveSpeed = data.moveSpeed;
            attackRange = data.meleeRange;
            attackDamage = data.meleeDamage;
            attackCooldown = data.attackCooldown;
            attackHitDelay = data.attackHitDelay;
            attackDuration = data.attackDuration;
            detectionRange = data.detectionRange;

            spitRange = data.spitRange;
            spitDamage = data.spitDamage;
            spitCooldown = data.spitCooldown;
            spitProjectileSpeed = data.spitProjectileSpeed;
            spitProjectilePrefab = data.spitProjectilePrefab;

            health.Initialize(data.maxHealth);
        }

        agent.speed = moveSpeed;
        agent.stoppingDistance = zombieType == ZombieType.Spitter
            ? Mathf.Max(0.5f, spitRange * 0.85f)
            : Mathf.Max(0.25f, attackRange * 0.8f);
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("ZombieAI: no object tagged 'Player' was found.", this);
            enabled = false;
            return;
        }

        player = playerObject.transform;
        playerHealth = playerObject.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = playerObject.GetComponentInChildren<PlayerHealth>();

        if (playerHealth == null)
            Debug.LogError("ZombieAI: PlayerHealth was not found on the Player or its children.", playerObject);

        if (animator == null)
            Debug.LogError("ZombieAI: no Animator was found in this zombie or its children.", this);

        if (agent != null && !agent.isOnNavMesh)
            Debug.LogError("ZombieAI: this zombie is not placed on a baked NavMesh.", this);
    }

    private void Update()
    {
        if (isDead || health.IsDead || player == null || agent == null || !agent.enabled)
            return;

        if (!agent.isOnNavMesh)
            return;

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > detectionRange)
        {
            agent.isStopped = true;
            UpdateMovementAnimation(0f);
            return;
        }

        float engagementRange = zombieType == ZombieType.Spitter ? spitRange : attackRange;

        if (isAttacking)
        {
            FacePlayer();
            UpdateMovementAnimation(0f);
            return;
        }

        if (distance > engagementRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
            UpdateMovementAnimation(agent.velocity.magnitude);
        }
        else
        {
            agent.isStopped = true;
            FacePlayer();
            UpdateMovementAnimation(0f);

            if (Time.time >= nextAttackTime)
                StartCoroutine(PerformAttack());
        }
    }

    private bool HasClearAttackPath()
    {
        Vector3 origin = transform.position + Vector3.up * 1.0f;
        Vector3 target = player.position + Vector3.up * 1.0f;
        Vector3 direction = target - origin;

        if (Physics.Raycast(origin, direction.normalized, out RaycastHit hit, direction.magnitude))
        {
            return hit.transform.root == player.root;
        }

        return false;
    }

    public void ApplyAttackHit()
    {
        if (isDead || !isAttacking || playerHealth == null || player == null)
            return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (zombieType == ZombieType.Spitter)
        {
            if (distance <= spitRange)
                LaunchSpitProjectile();
        }
        else if (distance <= attackRange && HasClearAttackPath())
        {
            playerHealth.TakeDamage(attackDamage);
        }
    }
    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        agent.isStopped = true;
        FacePlayer();

        float cooldown = zombieType == ZombieType.Spitter
            ? spitCooldown
            : attackCooldown;

        nextAttackTime = Time.time + Mathf.Max(0.1f, cooldown);

        if (animator != null)
        {
            if (zombieType == ZombieType.Spitter)
                animator.SetTrigger("Spit");
            else
                animator.SetTrigger("Attack");
        }

        if (zombieType == ZombieType.Spitter)
        {
            yield return new WaitForSeconds(0.8f);

            if (!isDead && isAttacking)
                ApplyAttackHit();

            yield return new WaitForSeconds(
                Mathf.Max(0.1f, attackDuration - 0.8f)
            );
        }
        else
        {
            yield return new WaitForSeconds(
                Mathf.Max(0.1f, attackDuration)
            );
        }

        isAttacking = false;

        if (!isDead && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = false;
    }

    private void LaunchSpitProjectile()
    {
        if (spitProjectilePrefab == null)
        {
            Debug.LogWarning("Spitter has no spit projectile prefab assigned in its EnemyData asset.", this);
            return;
        }

        Vector3 spawnPosition = spitSpawnPoint != null
            ? spitSpawnPoint.position
            : transform.position + Vector3.up * 1.25f + transform.forward * 0.5f;

        GameObject projectileObject = Instantiate(
            spitProjectilePrefab,
            spawnPosition,
            Quaternion.identity);

        SpitProjectile projectile = projectileObject.GetComponent<SpitProjectile>();
        if (projectile == null)
        {
            Debug.LogError("The spit projectile prefab needs a SpitProjectile component.", projectileObject);
            Destroy(projectileObject);
            return;
        }

        projectile.Launch(player.position + Vector3.up * 0.8f, spitDamage, spitProjectileSpeed);
    }

    private void FacePlayer()
    {
        if (player == null) return;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            8f * Time.deltaTime);
    }

    private void UpdateMovementAnimation(float speed)
    {
        if (animator != null)
            animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDead || health.IsDead) return;

        
        if (collision.gameObject.CompareTag("Damage"))
            health.TakeDamage(damagePerBullet);
    }

   
    public void Die()
    {
        if (isDead) return;
        isDead = true;

        StopAllCoroutines();
        isAttacking = false;

        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
                agent.isStopped = true;
            agent.enabled = false;
        }

        enabled = false;

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Spit");
            animator.CrossFade("Base Layer.Zombie Death", 0.05f, 0, 0f);
        }

        Collider rootCollider = GetComponent<Collider>();
        if (rootCollider != null)
            rootCollider.enabled = false;

        Destroy(gameObject, 4f);
    }
}
