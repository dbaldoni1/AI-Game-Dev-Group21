using UnityEngine;
using System.Collections.Generic;

public class NPCSpawner : MonoBehaviour
{
    [Header("References")]
    public Sprite npcSprite;
    public RoadGridGenerator roads;
    public Transform player;
    [Tooltip("Leave empty to use Camera.main")]
    public Camera cam;

    [Header("Appearance")]
    public Vector3 npcScale = Vector3.one;
    public int sortingOrder = 5;
    public float spriteFacingAngle = 0f;

    [Header("Density")]
    [Tooltip("How many NPCs at the very start")]
    public int startNpcs = 4;
    [Tooltip("The most NPCs allowed once fully ramped up")]
    public int targetNpcs = 25;
    [Tooltip("Seconds until the max is reached")]
    public float rampSeconds = 120f;
    [Tooltip("Spawn attempts per second while below the target")]
    public float spawnAttemptsPerSecond = 30f;
    [Tooltip("For the first second, allow spawning on-screen so the scene starts busy")]
    public bool fillScreenOnStart = true;
    [Header("Speed")]
    public float minSpeed = 10f;
    public float maxSpeed = 20f;

    [Header("Zones (multiples of the visible screen size)")]
    [Tooltip("Cars never spawn inside this. 1 = exactly the screen edge")]
    public float spawnInner = 1.15f;
    [Tooltip("Cars spawn between Inner and Outer")]
    public float spawnOuter = 1.8f;
    [Tooltip("Cars outside this get removed. Must be bigger than Outer")]
    public float despawnAt = 2.3f;

    private readonly List<GameObject> activeNpcs = new List<GameObject>();
    private readonly HashSet<Vector2Int> roadCells = new HashSet<Vector2Int>();
    private float spawnBudget;

    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    void OnEnable()  { roads.OnRoadCellSpawned += HandleRoadCell; }
    void OnDisable() { roads.OnRoadCellSpawned -= HandleRoadCell; }

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    // Just remember every road cell. Spawning happens on a timer in Update,
    // so it no longer depends on new road being generated.
    void HandleRoadCell(Vector2Int cell)
    {
        roadCells.Add(cell);
    }

    void Update()
    {
        Vector2 center = cam.transform.position;
        Vector2 half = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);

        DespawnFarNpcs(center, half * despawnAt);

        bool filling = fillScreenOnStart && Time.timeSinceLevelLoad < 1f;
        Vector2 inner = filling ? Vector2.zero : half * spawnInner;
        Vector2 outer = half * spawnOuter;

        // difficulty goes from 0 to 1 over rampSeconds, then stays at 1
        float difficulty = Mathf.Clamp01(Time.timeSinceLevelLoad / rampSeconds);
        int currentTarget = Mathf.RoundToInt(Mathf.Lerp(startNpcs, targetNpcs, difficulty));

        spawnBudget = Mathf.Min(spawnBudget + Time.deltaTime * spawnAttemptsPerSecond, 50f);
        while (spawnBudget >= 1f && activeNpcs.Count < currentTarget)
        {
            spawnBudget -= 1f;
            TrySpawn(center, inner, outer);
        }
    }

    bool TrySpawn(Vector2 center, Vector2 inner, Vector2 outer)
    {
        if (roadCells.Count == 0) return false;

        // Pick a random point in the outer rectangle, then snap it to a grid cell
        float size = roads.CellSize;
        Vector2 p = center + new Vector2(Random.Range(-outer.x, outer.x), Random.Range(-outer.y, outer.y));
        Vector2Int cell = new Vector2Int(Mathf.RoundToInt(p.x / size), Mathf.RoundToInt(p.y / size));
        if (!roadCells.Contains(cell)) return false;

        // Check the snapped position is still in the spawn zone (off-screen, but not too far)
        Vector2 spawnPos = (Vector2)cell * size;
        Vector2 offset = spawnPos - center;
        if (Inside(offset, inner) || !Inside(offset, outer)) return false;

        if (IsOccupied(spawnPos, size)) return false;

        List<Vector2Int> open = new List<Vector2Int>(4);
        foreach (Vector2Int d in Dirs)
            if (roads.RoadOpens(cell, d)) open.Add(d);
        if (open.Count == 0) return false;

        Vector2Int heading = open[Random.Range(0, open.Count)];
        float lane = Random.value < 0.5f ? -1f : 1f;
        float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - spriteFacingAngle;

        GameObject npc = CreateNpc(spawnPos, angle);
        npc.GetComponent<NpcMovement>().Init(roads, heading, lane);
        activeNpcs.Add(npc);
        return true;
    }

    static bool Inside(Vector2 offset, Vector2 halfExtents)
    {
        return Mathf.Abs(offset.x) <= halfExtents.x && Mathf.Abs(offset.y) <= halfExtents.y;
    }

    // Don't stack two cars on the same cell
    bool IsOccupied(Vector2 pos, float radius)
    {
        float r2 = radius * radius;
        foreach (GameObject npc in activeNpcs)
            if (npc != null && ((Vector2)npc.transform.position - pos).sqrMagnitude < r2)
                return true;
        return false;
    }

    void DespawnFarNpcs(Vector2 center, Vector2 despawnHalf)
    {
        for (int i = activeNpcs.Count - 1; i >= 0; i--)
        {
            GameObject npc = activeNpcs[i];
            if (npc == null) { activeNpcs.RemoveAt(i); continue; }

            if (!Inside((Vector2)npc.transform.position - center, despawnHalf))
            {
                activeNpcs.RemoveAt(i);
                Destroy(npc);
            }
        }
    }

    GameObject CreateNpc(Vector2 pos, float angle)
    {
        GameObject npc = new GameObject("NPC");
        npc.transform.position = pos;
        npc.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        npc.transform.localScale = npcScale;

        SpriteRenderer sr = npc.AddComponent<SpriteRenderer>();
        sr.sprite = npcSprite;
        sr.sortingOrder = sortingOrder;

        // kinematic, like the player, because NpcMovement moves it with MovePosition
        Rigidbody2D rb = npc.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        BoxCollider2D box = npc.AddComponent<BoxCollider2D>();
        box.size = npcSprite.bounds.size;
        box.offset = npcSprite.bounds.center;

        NpcMovement move = npc.AddComponent<NpcMovement>();
        move.spriteFacingAngle = spriteFacingAngle;
        move.moveSpeed = Random.Range(minSpeed, maxSpeed);
        return npc;
    }
}