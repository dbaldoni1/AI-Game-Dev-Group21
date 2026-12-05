using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public TMP_Text scoreText;           // drag ScoreText in here
    public float pointsPerSecond = 10f;  // how fast the score climbs

    private float score = 0f;
    private bool scoring = true;

    void Update()
    {
        if (!scoring) return;

        score += pointsPerSecond * Time.deltaTime;
        scoreText.text = "Score: " + Mathf.FloorToInt(score);
    }

    // call this when the player dies, so the score freezes
    public void StopScoring()
    {
        scoring = false;
    }

    // other scripts can read the final score through this
    public int GetScore()
    {
        return Mathf.FloorToInt(score);
    }
}