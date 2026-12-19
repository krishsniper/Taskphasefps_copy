using UnityEngine;

public class DestroyAfterTIme : MonoBehaviour
{
    public float time;

    void Start()
    {
        Destroy(gameObject, time);
    }

}
