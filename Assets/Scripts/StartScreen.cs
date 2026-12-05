using UnityEngine;
using System.Collections;

// displays start screen that can be closed by pressing any key
public class StartScreen : MonoBehaviour
{
    public GameObject panel;    // start screen panel

    // pressing R to restart doesn't show the intro again
    private static bool hasSeenIntro = false;
    private bool waiting = false;

    // pause on game start
    void Start()
    {
        if (hasSeenIntro)
        {
            panel.SetActive(false);
            return;
        }

        panel.SetActive(true);
        Time.timeScale = 0f;
        waiting = true;
    }

    void Update()
    {
        if (waiting && Input.anyKeyDown) StartCoroutine(Begin());
    }

    IEnumerator Begin()
    {
        waiting = false;
        panel.SetActive(false);
        hasSeenIntro = true;

        // wait to read movement inputs until menu is closed
        yield return new WaitForEndOfFrame();
        Time.timeScale = 1f;
    }
}