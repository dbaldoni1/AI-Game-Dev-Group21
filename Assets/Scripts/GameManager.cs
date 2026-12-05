using UnityEngine;
using UnityEngine.SceneManagement;

// This script manages win/loss
public class GameManager : MonoBehaviour
{
    public static bool IsGameOver { get; private set; }

    public ScoreManager scoreManager;

    void Awake()
    {
        IsGameOver = false;
        Time.timeScale = 1f;
    }

    // When the enemy crashes into the player
    public static void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        Time.timeScale = 0f;
    }

    // Restart when R is pressed
    public KeyCode restartKey = KeyCode.R;
    void Update()
    {
        if (IsGameOver && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;
            IsGameOver = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void OnGUI()
    {
        if (!IsGameOver) return;

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle big = new GUIStyle(GUI.skin.label);
        big.alignment = TextAnchor.MiddleCenter;
        big.fontSize = 48;
        big.fontStyle = FontStyle.Bold;

        GUIStyle small = new GUIStyle(big);
        small.fontSize = 24;
        small.fontStyle = FontStyle.Normal;

        GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 80), "YOU CRASHED", big);
        GUI.Label(new Rect(0, Screen.height * 0.35f + 80, Screen.width, 50), "Score: " + scoreManager.GetScore(), small);
        GUI.Label(new Rect(0, Screen.height * 0.35f + 130, Screen.width, 50), "Press " + restartKey + " to restart", small);
    }
}
