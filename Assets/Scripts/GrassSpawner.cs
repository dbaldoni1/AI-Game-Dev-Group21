using UnityEngine;
using System.Collections.Generic;

public class GrassSpawner : MonoBehaviour
{
    public GameObject grassPrefab;   // your tiled grass prefab (drag it in)
    public Camera cam;               // leave empty to use the Main Camera
    public int tilesPerChunk = 4;    // how many texture tiles wide and tall each chunk is
    public int radius = 2;           // how many chunks out from the center to keep spawned

    private Vector2 chunkLocalSize;  // chunk size in the sprite's own units (what the Sprite Renderer's Size field uses)
    private Vector2 chunkWorldSize;  // chunk size in the world, after the prefab's scale is applied
    private Dictionary<Vector2Int, GameObject> chunks = new Dictionary<Vector2Int, GameObject>();
    private Vector2Int lastCenter = new Vector2Int(int.MaxValue, int.MaxValue);

    void Start()
    {
        if (cam == null) cam = Camera.main;

        // measure one texture tile from the sprite, then make each chunk a whole number of tiles
        Vector2 tileSize = grassPrefab.GetComponent<SpriteRenderer>().sprite.bounds.size;
        chunkLocalSize = tileSize * tilesPerChunk;

        // the prefab's scale stretches everything, so include it to get the real size in the world
        Vector3 s = grassPrefab.transform.localScale;
        chunkWorldSize = new Vector2(chunkLocalSize.x * s.x, chunkLocalSize.y * s.y);
    }

    void Update()
    {
        // which chunk is the center of the screen in?
        Vector3 c = cam.transform.position;
        Vector2Int center = new Vector2Int(
            Mathf.RoundToInt(c.x / chunkWorldSize.x),
            Mathf.RoundToInt(c.y / chunkWorldSize.y));

        // only do any work when we've moved into a new chunk
        if (center == lastCenter) return;
        lastCenter = center;

        SpawnAround(center);
        DespawnFar(center);
    }

    void SpawnAround(Vector2Int center)
    {
        for (int x = center.x - radius; x <= center.x + radius; x++)
        {
            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                Vector2Int key = new Vector2Int(x, y);
                if (chunks.ContainsKey(key)) continue;

                Vector3 pos = new Vector3(x * chunkWorldSize.x, y * chunkWorldSize.y, grassPrefab.transform.position.z);
                GameObject chunk = Instantiate(grassPrefab, pos, Quaternion.identity, transform);

                SpriteRenderer sr = chunk.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Tiled;   // NEW: force Tiled mode, so the size below actually applies
                sr.size = chunkLocalSize;

                chunks.Add(key, chunk);
            }
        }
    }

    void DespawnFar(Vector2Int center)
    {
        // collect first, delete second: you can't change a Dictionary while looping over it
        List<Vector2Int> toRemove = new List<Vector2Int>();

        foreach (var pair in chunks)
        {
            if (Mathf.Abs(pair.Key.x - center.x) > radius + 1 || Mathf.Abs(pair.Key.y - center.y) > radius + 1)
            {
                toRemove.Add(pair.Key);
            }
        }

        foreach (Vector2Int key in toRemove)
        {
            Destroy(chunks[key]);
            chunks.Remove(key);
        }
    }
}