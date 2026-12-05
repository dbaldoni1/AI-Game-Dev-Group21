using UnityEngine;

public class LaneMovement : MonoBehaviour
{
    public RoadGridGenerator roads;         // drag the RoadGrid object in here
    public float moveSpeed = 6f;            // how fast the car drives
    public float laneSnapSpeed = 14f;       // how fast the car slides sideways into a lane
    public float rotateSpeed = 720f;        // how fast the car sprite turns, in degrees per second
    public float frontOffset = 1f;          // about half the car's length, so we check at the nose
    public float inputBufferTime = 0.3f;    // how long a key press waits for a chance to work

    private Rigidbody2D rb;
    private Vector2Int heading = Vector2Int.up;   // the direction the car is driving
    private float lane = 1f;                      // which side of the center line: -1 or +1
    private Vector2Int queuedKey;                 // the most recent arrow key press
    private float queueTimer = 0f;                // how much longer that key press stays valid

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // ignore input if paused

        // only remember key presses here; the car reacts to them in FixedUpdate
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) QueueKey(Vector2Int.up);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) QueueKey(Vector2Int.down);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) QueueKey(Vector2Int.left);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) QueueKey(Vector2Int.right);
    }

    void QueueKey(Vector2Int key)
    {
        queuedKey = key;
        queueTimer = inputBufferTime;
    }

    void FixedUpdate()
    {
        if (roads.CellSize <= 0f) return;   // the road generator isn't ready yet

        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;

        // 1. try to act on a waiting key press
        if (queueTimer > 0f)
        {
            queueTimer -= dt;
            if (TryKey(queuedKey, pos)) queueTimer = 0f;
        }

        // 2. slide sideways into the right lane
        pos = SnapToLane(pos, dt);

        // 3. drive forward, unless the car's nose would leave the road
        Vector2 forward = new Vector2(heading.x, heading.y);
        Vector2 next = pos + forward * moveSpeed * dt;
        if (roads.IsRoadAt(next + forward * frontOffset))
        {
            pos = next;
        }

        rb.MovePosition(pos);

        // 4. rotate the car to face the way it's driving
        float targetAngle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f;
        rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, targetAngle, rotateSpeed * dt));
    }

    // decides what a key press does. returns true if the press was used up
    bool TryKey(Vector2Int key, Vector2 pos)
    {
        // pressing the direction you're already going does nothing
        if (key == heading) return true;

        // no reversing, just like Snake
        Vector2Int behind = new Vector2Int(-heading.x, -heading.y);
        if (key == behind) return true;

        Vector2Int cell = roads.CellOf(pos);

        // a road branches off that way: turn onto it
        if (roads.RoadOpens(cell, key))
        {
            heading = key;
            lane = SideOfCenter(pos, cell);
            return true;
        }

        // otherwise, slide into the lane on that side, if we're not already in it
        float wantedLane = key.x + key.y;   // left or down = -1, right or up = +1
        if (roads.IsMainRoad(cell) && lane != wantedLane)
        {
            lane = wantedLane;
            return true;
        }

        // nothing works right now, so keep the key press waiting
        return false;
    }

    // after a turn: which side of the new road's center line is the car on?
    float SideOfCenter(Vector2 pos, Vector2Int cell)
    {
        float size = roads.CellSize;
        float offset = (heading.x != 0) ? pos.y - cell.y * size : pos.x - cell.x * size;
        return offset >= 0f ? 1f : -1f;
    }

    // slides the car across the road toward the center of its lane
    Vector2 SnapToLane(Vector2 pos, float dt)
    {
        Vector2Int cell = roads.CellOf(pos);
        float size = roads.CellSize;
        bool drivingSideways = heading.x != 0;   // heading left or right, so "across the road" is the Y axis

        // the middle of the road we're on, measured across it
        float middle = (drivingSideways ? cell.y : cell.x) * size;

        // 0 means dead center (back roads); main road lanes sit a quarter-cell off center
        float offset = 0f;
        if (roads.IsMainRoad(cell))
        {
            // if we're about to enter a back road, line up with its center instead of a lane
            Vector2Int ahead = new Vector2Int(cell.x + heading.x, cell.y + heading.y);
            if (!roads.IsBackRoad(ahead)) offset = lane * size * 0.25f;
        }

        float target = middle + offset;
        if (drivingSideways) pos.y = Mathf.MoveTowards(pos.y, target, laneSnapSpeed * dt);
        else pos.x = Mathf.MoveTowards(pos.x, target, laneSnapSpeed * dt);
        return pos;
    }
}