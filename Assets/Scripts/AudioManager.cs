using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource soundObject;

    public static AudioManager instance;
    private static float volume = 0.5f;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        
        volume = VolumeSlider.SavedValue;
    }

    public void ChangeGlobalVolume(float newVolume)
    {
        if (newVolume > 1f)
        {
            volume = 1f;
        }
        else if (newVolume < 0f)
        {
            volume = 0f;
        }
        else
        {
            volume = newVolume;
        }
    }

    public void PlaySound(AudioClip audioClip, Transform spawnTransform, float localVolume, bool randomizePitch = false)
    {
        // Spawn a temporary game object to play the sound effect
        AudioSource audioSource = Instantiate(soundObject, spawnTransform.position, Quaternion.identity);
        audioSource.clip = audioClip;
        audioSource.volume = volume * localVolume;

        if (randomizePitch)
        {
            audioSource.pitch = Random.Range(0.8f, 1.2f);
        }

        audioSource.Play();

        // Get the length of the sound effect
        float clipLength = audioSource.clip.length / Mathf.Abs(audioSource.pitch);

        // Destroy the game object when the sound is done playing
        Destroy(audioSource.gameObject, clipLength);
    }
}
