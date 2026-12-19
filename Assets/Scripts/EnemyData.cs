using UnityEngine;

public enum ZombieType
{
    Walker,
    Runner,
    Spitter
}

[CreateAssetMenu(fileName = "NewEnemyData", menuName = "Game/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName = "Walker";
    public ZombieType zombieType = ZombieType.Walker;

    [Header("Shared zombie stats")]
    public int maxHealth = 100;
    public float moveSpeed = 2.5f;
    public float detectionRange = 25f;

    [Header("Melee attack - Walker and Runner")]
    public float meleeRange = 1.8f;
    public int meleeDamage = 15;
    public float attackCooldown = 1.5f;
    public float attackHitDelay = 0.55f;
    public float attackDuration = 1.2f;

    [Header("Ranged attack - Spitter")]
    public float spitRange = 8f;
    public int spitDamage = 12;
    public float spitCooldown = 2.5f;
    public float spitProjectileSpeed = 9f;
    public GameObject spitProjectilePrefab;

    
    [Header("Legacy firearm-enemy fields")]
    public float attackDistance = 5f;
    public float maxVisionDistance = 20f;
    public float fireRate = 1f;
    public float bloom = 0f;
    public float minChasingHealth = 30f;
}
