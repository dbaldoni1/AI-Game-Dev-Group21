using UnityEngine;
using System.Collections.Generic;

// same driving rules as LaneMovement, but the "key presses" are random decisions
public class NpcMovement : MonoBehaviour
{
    public float moveSpeed = 4f;            // a bit slower than the player
    public float laneSnapSpeed = 14f;
    public float rotateSpeed = 720f;
    public float frontOffset = 1f;
    public float turnChance = 0.4f;         // chance to turn at each cell that offers a turn
    public float spriteFacingAngle = 0f;

    private RoadGridGenerator roads;
    private Rigidbody2D rb;
    private Vector2Int heading = Vector2Int.up;
    private float lane = 1f;

    private Vector2Int lastCell = new Vector2Int(int.MaxValue, int.MaxValue);
    private Vector2Int plannedTurn;         // the turn chosen for the current cell (zero = none)

    // called by NpcSpawner right after the NPC is created
    public void Init(RoadGridGenerator roadGrid, Vector2Int startHeading, float startLane)
    {
        roads = roadGrid;
        heading = startHeading;
        lane = startLane;
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (roads == null || roads.CellSize <= 0f) return;

        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;
        Vector2Int cell = roads.CellOf(pos);

        // 1. entering a new cell: decide whether to turn here
        if (cell != lastCell)
        {
            lastCell = cell;
            plannedTurn = Vector2Int.zero;
            if (Random.value < turnChance) plannedTurn = PickTurn(cell, false);
        }

        // 2. once the car has passed the middle of the cell, take the planned turn
        if (plannedTurn != Vector2Int.zero)
        {
            Vector2 center = new Vector2(cell.x, cell.y) * roads.CellSize;
            Vector2 forward = new Vector2(heading.x, heading.y);
            if (Vector2.Dot(center - pos, forward) <= 0f)
            {
                heading = plannedTurn;
                lane = SideOfCenter(pos, cell);
                plannedTurn = Vector2Int.zero;
            }
        }

        // 3. slide into the right lane
        pos = SnapToLane(pos, dt);

        // 4. drive forward, unless the nose would leave the road
        Vector2 fwd = new Vector2(heading.x, heading.y);
        Vector2 next = pos + fwd * moveSpeed * dt;
        if (roads.IsRoadAt(next + fwd * frontOffset))
        {
            pos = next;
        }
        else
        {
            // dead end: unlike the player, an NPC picks a new way (reversing allowed) so it never gets stuck
            Vector2Int newHeading = PickTurn(cell, true);
            if (newHeading != Vector2Int.zero)
            {
                heading = newHeading;
                lane = SideOfCenter(pos, cell);
            }
        }

        rb.MovePosition(pos);

        float targetAngle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - spriteFacingAngle;
        rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, targetAngle, rotateSpeed * dt));
    }

    // picks a random direction the road branches toward (never straight ahead, never behind unless allowed)
    Vector2Int PickTurn(Vector2Int cell, bool allowReverse)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Vector2Int behind = new Vector2Int(-heading.x, -heading.y);

        List<Vector2Int> options = new List<Vector2Int>();
        foreach (Vector2Int d in dirs)
        {
            if (d == heading) continue;
            if (d == behind && !allowReverse) continue;
            if (roads.RoadOpens(cell, d)) options.Add(d);
        }

        // when stuck, going straight isn't an option, but a plain reverse is the fallback
        if (options.Count == 0 && allowReverse && roads.RoadOpens(cell, behind)) options.Add(behind);
        if (options.Count == 0) return Vector2Int.zero;

        return options[Random.Range(0, options.Count)];
    }

    float SideOfCenter(Vector2 pos, Vector2Int cell)
    {
        float size = roads.CellSize;
        float offset = (heading.x != 0) ? pos.y - cell.y * size : pos.x - cell.x * size;
        return offset >= 0f ? 1f : -1f;
    }

    Vector2 SnapToLane(Vector2 pos, float dt)
    {
        Vector2Int cell = roads.CellOf(pos);
        float size = roads.CellSize;
        bool drivingSideways = heading.x != 0;

        float middle = (drivingSideways ? cell.y : cell.x) * size;

        float offset = 0f;
        if (roads.IsMainRoad(cell))
        {
            Vector2Int ahead = new Vector2Int(cell.x + heading.x, cell.y + heading.y);
            if (!roads.IsBackRoad(ahead)) offset = lane * size * 0.25f;
        }

        float target = middle + offset;
        if (drivingSideways) pos.y = Mathf.MoveTowards(pos.y, target, laneSnapSpeed * dt);
        else pos.x = Mathf.MoveTowards(pos.x, target, laneSnapSpeed * dt);
        return pos;
    }
}