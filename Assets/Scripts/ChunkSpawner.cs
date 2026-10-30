using UnityEngine;
using System.Collections.Generic;

public class ChunkSpawner : MonoBehaviour
{
    public GameObject roadSegmentPrefab;  // drag your Road Prefab in here
    public Transform player;              // drag the Player object in here
    public float segmentLength;     // the height of one road tile, in Unity units
    public int segmentsBehindToStart = 1;  // how many segments to spawn behind the starting point
    public int segmentsAheadToKeep = 3;   // how many segments to always have spawned ahead
    public float despawnDistanceBehind = 20f;  // how far behind the player before a segment gets destroyed
    private float nextSpawnY = 0f;        // the Y position where the next segment should go
    private List<GameObject> activeSegments = new List<GameObject>();

    

    void Start()
    {
        segmentLength = roadSegmentPrefab.GetComponent<SpriteRenderer>().bounds.size.y;

        // start the stack lower, so some road exists behind the player too
        nextSpawnY = -segmentsBehindToStart * segmentLength;

        // spawn the behind segments plus the ahead segments
        int totalToSpawn = segmentsBehindToStart + segmentsAheadToKeep;
        for (int i = 0; i < totalToSpawn; i++)
        {
            SpawnSegment();
        }
    }

    void Update()
    {
        // if the player has driven far enough that we're running low on road ahead,
        // spawn another segment to stay ahead of them
        if (player.position.y > nextSpawnY - (segmentsAheadToKeep * segmentLength))
        {
            SpawnSegment();
        }
        
        DespawnOldSegments();
    }

    void SpawnSegment()
    {
        Vector3 spawnPosition = new Vector3(0f, nextSpawnY, 0f);
        GameObject newSegment = Instantiate(roadSegmentPrefab, spawnPosition, roadSegmentPrefab.transform.rotation);            activeSegments.Add(newSegment);

        // move the marker up by one segment's length, so the next spawn stacks on top
        nextSpawnY += segmentLength;
    }

    void DespawnOldSegments()
    {
        // is there at least one segment to check?
        if (activeSegments.Count == 0) return;

        GameObject oldest = activeSegments[0];

        // has the player driven far enough past this segment that it's safe to remove?
        if (player.position.y - oldest.transform.position.y > despawnDistanceBehind)
        {
            activeSegments.RemoveAt(0);   // remove it from our tracking list
            Destroy(oldest);              // actually remove it from the game
        }
    }
}