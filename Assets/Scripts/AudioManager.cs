using UnityEngine;
using System.Collections;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    void Awake()
    {
        instance = this;
    }

    public void playSFX(AudioClip audioclip, float volume = 1f)
    {
        StartCoroutine(PlaySFXCoroutine(audioclip, volume));
    }

    IEnumerator PlaySFXCoroutine(AudioClip audioclip,float volume = 1f)
    {
        AudioSource audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = audioclip;
        audioSource.volume = volume;
        audioSource.Play();
        yield return new WaitForSeconds(audioclip.length * 2f);
        Destroy(audioSource);
    }

}
