using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScoreCounter : MonoBehaviour
{
    [Header("Dynamic")]
    public int score = 0;

    [Header("Display")]
    [SerializeField] private string prefix = "Current Score: ";
    [SerializeField] private Text uiText;

    void Awake()
    {
        if (uiText == null)
        {
            uiText = GetComponent<Text>();
        }

        if (uiText == null)
        {
            uiText = GetComponentInChildren<Text>();
        }
    }

    void Update()
    {
        if (uiText != null)
        {
            uiText.text = $"{prefix}{score:#,0}";
        }
    }
}