using UnityEngine;
using System.Collections.Generic;

public class NPCSpawner : MonoBehaviour
{
    public Sprite npcSprite;
    public Vector3 npcScale = Vector3.one;
    public int sortingOrder = 5;
    public RoadGridGenerator roads;
    public Transform player;

    public int maxNpcs = 6;
    public float spawnChance = 0.05f;
    public float spawnCooldown = 2f;
    public float minSpawnDistance = 10f;
    public float despawnDistance = 40f;
    public float spriteFacingAngle = 0f;

    private List<GameObject> activeNpcs = new List<GameObject>();
    private float nextSpawnTime;

    void OnEnable() {
        Debug.Log("NpcSpawner enabled");
        roads.OnRoadCellSpawned += HandleRoadCell;
    }

    void OnDisable() {
        roads.OnRoadCellSpawned -= HandleRoadCell;
    }

    void Update() {
        DespawnFarNpcs();
    }

    void HandleRoadCell(Vector2Int cell)
    {
    Debug.Log("1: road cell event received " + cell);

    if (activeNpcs.Count >= maxNpcs) { Debug.Log("rejected: max npcs"); return; }
    if (Time.time < nextSpawnTime) { Debug.Log("rejected: cooldown"); return; }
    if (Random.value > spawnChance) { Debug.Log("rejected: chance roll"); return; }

    float size = roads.CellSize;
    Vector2 spawnPos = new Vector2(cell.x * size, cell.y * size);

    float dist = Vector2.Distance(spawnPos, player.position);
    if (dist < minSpawnDistance) { Debug.Log("rejected: too close " + dist); return; }

    Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
    List<Vector2Int> open = new List<Vector2Int>();
    foreach (Vector2Int d in dirs)
    {
        if (roads.RoadOpens(cell, d)) open.Add(d);
    }
    if (open.Count == 0) { Debug.Log("rejected: no open directions"); return; }

    Vector2Int heading = open[Random.Range(0, open.Count)];
    float lane = Random.value < 0.5f ? -1f : 1f;

    float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - spriteFacingAngle;
    GameObject npc = CreateNpc(spawnPos, angle);
    npc.GetComponent<NpcMovement>().Init(roads, heading, lane);

    activeNpcs.Add(npc);
    nextSpawnTime = Time.time + spawnCooldown;
    Debug.Log("SPAWNED an NPC at " + spawnPos);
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
        
        BoxCollider2D box = npc.AddComponent<BoxCollider2D>();
        box.size = npcSprite.bounds.size;
        box.offset = npcSprite.bounds.center;
        rb.useFullKinematicContacts = true;
 
        NpcMovement move = npc.AddComponent<NpcMovement>();
        move.spriteFacingAngle = spriteFacingAngle;
        return npc;
    }

    void DespawnFarNpcs()
    {
        // loop backwards so removing items doesn't skip any
        for (int i = activeNpcs.Count - 1; i >= 0; i--)
        {
            GameObject npc = activeNpcs[i];

            if (npc == null)
            {
                activeNpcs.RemoveAt(i);
                continue;
            }

            if (Vector2.Distance(npc.transform.position, player.position) > despawnDistance)
            {
                activeNpcs.RemoveAt(i);
                Destroy(npc);
            }
        }
    }
}
