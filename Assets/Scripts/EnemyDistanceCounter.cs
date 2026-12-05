using UnityEngine;
using TMPro;

// display distance between enemy and player
public class EnemyDistance : MonoBehaviour
{
    public TMP_Text distanceText;       // drag enemy text here
    public EnemySpawner enemySpawner;
    public Transform player;

    void Update()
    {
        GameObject enemy = enemySpawner.CurrentEnemy;

        if (enemy == null)
        {
            distanceText.text = "Waymo: --";
            return;
        }

        float dist = Vector2.Distance(enemy.transform.position, player.position);
        distanceText.text = "Enemy: " + dist.ToString("F0") + " m";
    }
}
