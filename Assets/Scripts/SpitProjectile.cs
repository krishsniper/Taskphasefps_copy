using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class SpitProjectile : MonoBehaviour
{
    public float lifetime = 5f;

    private Rigidbody rb;
    private Collider projectileCollider;
    private int damage;
    private bool launched;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        projectileCollider = GetComponent<Collider>();

        rb.useGravity = false;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        projectileCollider.isTrigger = true;
    }

    public void Launch(Vector3 targetPosition, int damageAmount, float speed)
    {
        damage = Mathf.Max(0, damageAmount);
        Vector3 direction = (targetPosition - transform.position).normalized;
        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;

        transform.forward = direction;
        rb.linearVelocity = direction * speed;
        launched = true;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!launched) return;

        // Do not destroy the projectile if it overlaps another zombie.
        if (other.GetComponentInParent<ZombieAI>() != null)
            return;

        PlayerHealth targetHealth = other.GetComponentInParent<PlayerHealth>();
        if (targetHealth != null)
            targetHealth.TakeDamage(damage);

        // Destroy on player hit or on solid world geometry.
        if (targetHealth != null || !other.isTrigger)
            Destroy(gameObject);
    }
}
