using UnityEngine;

// spawns an evil waymo off screen that will then chase the player
public class EnemySpawner : MonoBehaviour
{
    public Sprite enemySprite;
    public Vector3 enemyScale = Vector3.one;
    public int sortingOrder = 6;
    public float spriteFacingAngle = 180f;

    public RoadGridGenerator roads;
    public Transform player;
    public Camera cam;

    public float firstSpawnDelay = 5f;
    public float respawnDelay = 3f;
    public float minSpawnDistance = 14f;
    public float spawnRange = 8f;
    public float behindArc = 70f;
    public float loseDistance = 32f;
    public float stuckCheckTime = 3f;
    public float stuckMoveThreshold = 1f;
    public float graceTime = 6f;
    public float loseTime = 4f;

    public float enemyMoveSpeed = 5.5f;
    public float catchUpBonus = 10f;

    private GameObject enemy;
    private float nextSpawnTime;
    private Vector2 lastCheckPos;
    private float nextStuckCheck;
    private float spawnedAt;
    private float farTimer;
    public GameObject CurrentEnemy { get { return enemy; } }

    void Start()
    {
        if (cam == null) cam = Camera.main;
        nextSpawnTime = Time.time + firstSpawnDelay;
    }

    // determine what is offscreen
    float MinDistance()
    {
        float offscreen = 0f;
        if (cam != null && cam.orthographic)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            offscreen = Mathf.Sqrt(halfW * halfW + halfH * halfH) + 3f;
        }
        return Mathf.Max(minSpawnDistance, offscreen);
    }

    // distance at which the enemy will despawn
    float LoseDistance()
    {
        return Mathf.Max(loseDistance, MinDistance() + spawnRange + 25f);
    }

    void Update()
    {
        if (GameManager.IsGameOver) return;

        if (enemy != null)
        {
            // newl enemy gets a grace period before being despawned
            if (Time.time - spawnedAt < graceTime) return;

            Vector2 ePos = enemy.transform.position;
            float dist = Vector2.Distance(ePos, player.position);

            // short grace period after it goes beyond max distance in case it needs to make a turn away from the player to get to them faster
            if (dist > LoseDistance())
            {
                farTimer += Time.deltaTime;
                if (farTimer >= loseTime)
                {
                    RemoveEnemy("too far from player (" + dist.ToString("F1") + " units)");
                    return;
                }
            }
            else
            {
                farTimer = 0f;
            }

            // check if stuck
            if (Time.time >= nextStuckCheck)
            {
                float moved = Vector2.Distance(ePos, lastCheckPos);
                if (moved < stuckMoveThreshold)
                {
                    RemoveEnemy("stuck (moved only " + moved.ToString("F2") + " units)");
                    return;
                }
                lastCheckPos = ePos;
                nextStuckCheck = Time.time + stuckCheckTime;
            }
            return;
        }

        if (Time.time < nextSpawnTime || roads.CellSize <= 0f) return;

        nextSpawnTime = Time.time + 1f;

        // only have one enemy at a time
        if (GameObject.Find("EnemyCar") != null) return;

        Vector2 pos;
        if (TryFindSpawnPoint(out pos))
        {
            enemy = CreateEnemy(pos);
            if (enemy != null)
            {
                spawnedAt = Time.time;
                farTimer = 0f;
                lastCheckPos = pos;
                nextStuckCheck = Time.time + graceTime + stuckCheckTime;
            }
        }
        else
        {
            Debug.LogWarning("EnemySpawner: couldn't find a road behind the player to spawn on, retrying");
        }
    }

    void RemoveEnemy(string reason)
    {
        Debug.Log("EnemySpawner: removing enemy, reason: " + reason);
        Destroy(enemy);
        enemy = null;
        nextSpawnTime = Time.time + respawnDelay;
    }

    // look for a road offscreen and behind the player 
    bool TryFindSpawnPoint(out Vector2 pos)
    {
        Vector2 back = -(Vector2)player.up;
        float minDist = MinDistance();
        float maxDist = minDist + spawnRange;

        // first try straight behind, then check the sides
        float[] arcs = { behindArc, 90f };

        foreach (float arc in arcs)
        {
            for (int i = 0; i < 60; i++)
            {
                float turn = Random.Range(-arc, arc);
                Vector2 dir = Quaternion.Euler(0f, 0f, turn) * back;
                float dist = Random.Range(minDist, maxDist);
                Vector2 p = (Vector2)player.position + dir * dist;

                Vector2Int cell = roads.CellOf(p);
                if (!roads.IsMainRoad(cell)) continue;

                // snap to the cell center, then re-check it, since snapping can move the point a little
                Vector2 center = new Vector2(cell.x, cell.y) * roads.CellSize;
                if (Vector2.Distance(center, player.position) < minDist - roads.CellSize) continue;
                if (IsOnScreen(center)) continue;

                pos = center;
                return true;
            }
        }
        pos = Vector2.zero;
        return false;
    }

    bool IsOnScreen(Vector2 worldPos)
    {
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(worldPos);
        return v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
    }

    GameObject CreateEnemy(Vector2 pos)
    {
        GameObject go = new GameObject("EnemyCar");

        try
        {
            go.transform.position = pos;
            go.transform.localScale = enemyScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = enemySprite;
            sr.sortingOrder = sortingOrder;

            // kinematic movement
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.useFullKinematicContacts = true;

            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = enemySprite.bounds.size;
            box.offset = enemySprite.bounds.center;

            EnemyCarMovement move = go.AddComponent<EnemyCarMovement>();
            move.spriteFacingAngle = spriteFacingAngle;

            move.moveSpeed = enemyMoveSpeed;
            move.catchUpBonus = catchUpBonus;
            move.catchUpStartDistance = MinDistance() - 3f;
            move.Init(roads, player);

            Debug.Log("EnemySpawner: spawned enemy " + Vector2.Distance(pos, player.position).ToString("F1")
                + " units from the player (cell size " + roads.CellSize.ToString("F1")
                + ", lose distance " + LoseDistance().ToString("F1")
                + ", enemy speed " + move.moveSpeed.ToString("F1") + ")");
            return go;
        }
        catch (System.Exception e)
        {
            Debug.LogError("EnemySpawner: failed to build the enemy (is Enemy Sprite assigned?): " + e.Message);
            Destroy(go);
            return null;
        }
    }
}