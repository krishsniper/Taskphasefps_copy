using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    public void PlaySFX(AudioClip audioClip, float volume = 1f)
    {
        if (audioClip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(audioClip, volume);
    }

    // Keep existing calls from Gun, Enemy, PlayerHealth and PlayerMovement working.
    public void playSFX(AudioClip audioclip, float volume = 1f)
    {
        PlaySFX(audioclip, volume);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
