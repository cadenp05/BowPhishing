using System; 
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class VolumeSlider : MonoBehaviour
{
    [SerializeField] private Slider slider;
    private static float savedValue = 0.5f;
    public static float SavedValue => savedValue;
    public static event Action<float> OnVolumeChanged;

    private void Start()
    {
        slider.value = savedValue;

        slider.onValueChanged.AddListener(val => 
        {
            savedValue = val;
            OnVolumeChanged?.Invoke(val);
        });
    }
}
