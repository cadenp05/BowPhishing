using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ScoreCounter : MonoBehaviour
{
    public static ScoreCounter instance;
    public static int score = 0;

    [Header("Display")]
    [SerializeField] private string prefix = "Current Score: ";
    [SerializeField] private Text uiText;

    void Awake()
    {
        instance = this;

        if (uiText == null)
        {
            uiText = GetComponent<Text>();
        }

        if (uiText == null)
        {
            uiText = GetComponentInChildren<Text>();
        }

        // Reset the player's score when they start a new game
        if (SceneManager.GetActiveScene().name == "MainGame")
        {
            score = 0;
        }
    }

    void Update()
    {
        if (uiText != null)
        {
            uiText.text = $"{prefix}{score:#,0}";
        }
    }

    public static void AddScore(int points)
    {
        score += points;
    }
}