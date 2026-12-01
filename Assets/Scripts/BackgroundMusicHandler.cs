using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BackgroundMusicHandler : MonoBehaviour
{
    // Map each background song to the scenes it's supposed to play in
    private static Dictionary<AudioClip, BackgroundMusicHandler> instances = new Dictionary<AudioClip, BackgroundMusicHandler>();

    [SerializeField] private List<string> allowedScenes = new List<string> { "StartScreen", "OptionsScreen" };
    [SerializeField, Range(0f, 1f)] private float localVolume = 1f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        AudioClip clip = audioSource.clip;

        // Destroy if an object playing the current song already exists
        if (instances.TryGetValue(clip, out BackgroundMusicHandler existing) && existing != null && existing != this)
        {
            Destroy(gameObject);
            return;
        }

        instances[clip] = this;
        DontDestroyOnLoad(gameObject);

        UpdateVolume(VolumeSlider.SavedValue);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        VolumeSlider.OnVolumeChanged += UpdateVolume;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        VolumeSlider.OnVolumeChanged -= UpdateVolume;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!allowedScenes.Contains(scene.name))
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (audioSource != null && audioSource.clip != null)
        {
            if (instances.TryGetValue(audioSource.clip, out BackgroundMusicHandler existing) && existing == this)
            {
                instances.Remove(audioSource.clip);
            }
        }
    }

    private void UpdateVolume(float globalVolume)
    {
        if (audioSource != null)
        {
            audioSource.volume = globalVolume * localVolume;
        }
    }
}