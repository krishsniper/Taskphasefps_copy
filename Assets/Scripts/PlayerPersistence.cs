using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerPersistence : MonoBehaviour
{
    public static PlayerPersistence Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // a player already exists, remove the duplicate
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Put an empty object in each level, tag it "Respawn" (or make a PlayerStart tag)
        GameObject start = GameObject.FindWithTag("Respawn");
        if (start == null) return;

        // Disable the CharacterController/Rigidbody effect while teleporting
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;   // Unity 6 name (older: rb.velocity)
            rb.position = start.transform.position;
            rb.rotation = start.transform.rotation;
        }
        transform.SetPositionAndRotation(start.transform.position, start.transform.rotation);
    }
}