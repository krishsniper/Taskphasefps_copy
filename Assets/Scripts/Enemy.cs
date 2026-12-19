using System.Collections;
using System.Linq;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class Enemy : MonoBehaviour
{
    public int health = 100;
    public EnemyData data;
    public UnityEvent onDeath;
    private bool isDead;
    

    public GameObject bulletPrefab;
    public Transform bulletSpawnPoint;
    public GameObject weaponFlash;
    public float bloom;
    public float fireRate = 1f;
    private float lastShotTime = 0f;
    private Rigidbody rb;
    public Renderer rend;
    public Material HitMat;
    private Material originalMaterial;

    private NavMeshAgent agent;

    [Header("AI Settings")]

    public float currentPointIndex = 0;
    public Vector3 currentTarget;
    public float positionThreshold;
    public float idleTime = 5f;
    public float attackDistance = 5f;
    public float maxVisionDistance = 20f;
    public float minChasingHealth = 30f;
    public Transform[] patrolPoints;
    private float idleTimeCounter;
    private Transform playerTransform;
    private bool canSeePlayer;
    private Vector3 lastKnownPlayerPosition;
    public enum State { Idle, Patrolling, Chasing, Attacking }
    public State currentState = State.Idle;
    public AudioClip shootingSFX;


    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();
        originalMaterial = rend.material;
        agent = GetComponent<NavMeshAgent>();
        if (data != null)
        {
            health = data.maxHealth;
            agent.speed = data.moveSpeed;
            attackDistance = data.attackDistance;
            maxVisionDistance = data.maxVisionDistance;
            fireRate = data.fireRate;
            bloom = data.bloom;
            minChasingHealth = data.minChasingHealth;
        }
        playerTransform = GameObject.FindGameObjectWithTag("Player").GetComponent<Transform>();
        GameObject patrolPointParent = GameObject.FindWithTag("PatrolPoint");
        patrolPoints = patrolPointParent.GetComponentsInChildren<Transform>().Where(t => t != patrolPointParent.transform).ToArray();
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == "Damage")
        {
            health -= 10;
        }
        if(health <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(Blink());
        }
    }

    public void Die()
    {
        if (isDead) return;     
        isDead = true;
        enabled = false;        
        if (agent != null) agent.enabled = false;   

        if (onDeath.GetPersistentEventCount() > 0)
            onDeath.Invoke();
        else
            Destroy(gameObject);   
    }
    IEnumerator Blink()
    {
        rend.material = HitMat;
        yield return new WaitForSeconds(0.1f);
        rend.material = originalMaterial;
    }

    public void Update()
    {
        LookForPlayer();
        switch (currentState)
        {
            case State.Idle:
                Idle();
                break;
            case State.Patrolling:
                Patrolling();
                break;
            case State.Attacking:
                Attack();
                break;
            case State.Chasing:
                Chasing();
                break;

        }
        rb.linearVelocity = Vector3.zero;
        LookAtPlayer();
        SetLastKnownPlayerPosition();
    }
    private void LookForPlayer()
    {
        Vector3 directionToPlayer = playerTransform.position - transform.position;
        if(Physics.Raycast(transform.position,directionToPlayer,out RaycastHit hit, maxVisionDistance))
        {
            canSeePlayer = hit.transform == playerTransform;

            if(canSeePlayer && currentState != State.Attacking)
            {
                currentState = State.Chasing;
            }
        }


    }
    private void Idle()
    {
        agent.ResetPath();
        idleTimeCounter -= Time.deltaTime;
        if(idleTimeCounter <= 0)
        {
            currentState = State.Patrolling;
            idleTimeCounter = idleTime;
        }
    }
    private void Patrolling()
    {
        if (Vector3.Distance(currentTarget, transform.position) < positionThreshold)
        {
            float chance = Random.Range(0f, 100f);
            if(chance < 10)
            {
                currentState = State.Idle;
                return;
            }
            currentPointIndex++;
            currentTarget = patrolPoints[(int)currentPointIndex % patrolPoints.Length].position;
        }
        else
        {
            agent.SetDestination(currentTarget);
        }
    }
    private void Attack()
    {
        idleTimeCounter = idleTime;
        agent.ResetPath();
        Shoot();
        if(Vector3.Distance(transform.position, playerTransform.position) > attackDistance || !canSeePlayer)
        {
            if(health < minChasingHealth)
            {
                currentState = State.Patrolling;
            }
            else
            {
                currentState = State.Chasing;
            }
        }
    }
    private void Chasing()
    {
        idleTimeCounter = idleTime;
        agent.SetDestination(lastKnownPlayerPosition);
        if (health < minChasingHealth)
        {
            currentState = State.Patrolling;
        }
        else if (Vector3.Distance(transform.position, playerTransform.position) <= attackDistance && canSeePlayer)
        {
            currentState = State.Attacking;
        }
        else if(Vector3.Distance(transform.position, playerTransform.position) > maxVisionDistance)
        {
            currentState = State.Patrolling;
        }
        else if(Vector3.Distance(transform.position, playerTransform.position) < positionThreshold && !canSeePlayer)
        {
            currentState = State.Patrolling;
        }
    }
    private void LookAtPlayer()
    {
        if (canSeePlayer)
        {
            transform.LookAt(new Vector3(playerTransform.position.x,transform.position.y, playerTransform.position.z));
        }
    }
    private void SetLastKnownPlayerPosition()
    {
        if (canSeePlayer)
        {
            lastKnownPlayerPosition = playerTransform.position;
        }
    }
    public void Shoot()
    {
        if (Time.time >lastShotTime + fireRate)
        {
            Vector3 directionToPlayer = playerTransform.position - transform.position;
            directionToPlayer.Normalize();
            Quaternion bulletRotation = Quaternion.LookRotation(directionToPlayer);
            float maxInaccuracy = 10f;
            float currentInaccuracy = bloom * maxInaccuracy;
            float randomYaw = Random.Range(-currentInaccuracy, currentInaccuracy);
            float randomPitch = Random.Range(-currentInaccuracy, currentInaccuracy);
            bulletRotation *= Quaternion.Euler(randomPitch, randomYaw + 90, 0f);
            AudioManager.instance.playSFX(shootingSFX, 0.5f);
            Instantiate(bulletPrefab, bulletSpawnPoint.position, bulletRotation);
            Instantiate(weaponFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation);
            lastShotTime = Time.time;
        }
    }

}
