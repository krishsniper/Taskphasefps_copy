using UnityEngine;
using UnityEngine.Serialization;

public class Bullet : MonoBehaviour
{
    public float speed = 15f;
    [FormerlySerializedAs("lifeTime")] public float lifetime = 5f;
    [FormerlySerializedAs("bossDamage")] public int damage = 10;
    bool spent;

    void Start()
    {
        GetComponent<Rigidbody>().linearVelocity = -transform.right * speed;
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (spent) return;
        spent = true;
        var target = collision.collider;
        var second = target.GetComponentInParent<FleshBloomPhase2>();
        var first = target.GetComponentInParent<MonsterPSXPhase1>();
        if (second) second.TakeDamage(damage);
        else if (first) first.TakeDamage(damage);
        else
        {
            // Support other scenes still using the original SimpleMonsterAI component.
            for (var t = target.transform; t; t = t.parent)
            {
                var old = t.GetComponent("SimpleMonsterAI");
                if (!old) continue;
                old.SendMessage("TakeDamage", damage);
                break;
            }
        }
        Destroy(gameObject);
    }
}
