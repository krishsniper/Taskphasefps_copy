using UnityEngine;

public class DeathKnockback : MonoBehaviour
{
    public float force = 8f;          
    public float upwardForce = 3f;    
    public float destroyDelay = 1f;   
    public void Knockback()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        Vector3 direction = -transform.forward;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            direction = transform.position - player.transform.position;
            direction.y = 0f;
            direction.Normalize();
        }

        rb.isKinematic = false;
        rb.AddForce(direction * force + Vector3.up * upwardForce, ForceMode.Impulse);

        Destroy(gameObject, destroyDelay);
    }
}
