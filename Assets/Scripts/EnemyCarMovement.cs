using UnityEngine;
using System.Collections.Generic;

// chases the player along the road grid and ends the game when they collide
public class EnemyCarMovement : MonoBehaviour
{
    public float moveSpeed = 5.5f;
    public float catchUpStartDistance = 20f;
    public float catchUpRange = 15f;
    public float catchUpBonus = 4f;
    public float rotateSpeed = 720f;
    public float spriteFacingAngle = 0f;
    public float crashDistance = 0.8f;
    public int searchLimit = 1500;
    public bool logSpeed = true;

    private RoadGridGenerator roads;
    private Transform player;
    private Rigidbody2D rb;
    private Collider2D myCol;
    private Collider2D playerCol;

    private Vector2Int lastCell = new Vector2Int(int.MaxValue, int.MaxValue);
    private Vector2Int lastPlayerCell = new Vector2Int(int.MaxValue, int.MaxValue);
    private Vector2Int nextCell;

    private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    // save previous search results
    private float logTimer, enemyTravel, playerTravel;
    private Vector2 prevPlayerPos;
    private bool havePrevPlayerPos;

    private Queue<Vector2Int> frontier = new Queue<Vector2Int>();
    private Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

    // called by EnemySpawner at spawn
    public void Init(RoadGridGenerator roadGrid, Transform playerTransform)
    {
        roads = roadGrid;
        player = playerTransform;
        rb = GetComponent<Rigidbody2D>();
        myCol = GetComponent<Collider2D>();
        playerCol = player.GetComponent<Collider2D>();
        if (playerCol == null) playerCol = player.GetComponentInChildren<Collider2D>();
    }

    void FixedUpdate()
    {
        if (roads == null || player == null || roads.CellSize <= 0f) return;
        if (GameManager.IsGameOver) return;

        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;
        Vector2 playerPos = player.position;

        if (HitPlayer(pos, playerPos))
        {
            GameManager.GameOver();
            return;
        }

        Vector2Int myCell = roads.CellOf(pos);
        Vector2Int playerCell = roads.CellOf(playerPos);

        // only re-plan when either car has moved into a new cell
        if (myCell != lastCell || playerCell != lastPlayerCell)
        {
            lastCell = myCell;
            lastPlayerCell = playerCell;
            nextCell = FindNextCell(myCell, playerCell);
        }

        // approach faster while offscreen
        float dist = Vector2.Distance(pos, playerPos);
        float bonus = Mathf.Clamp01((dist - catchUpStartDistance) / catchUpRange) * catchUpBonus;
        float step = (moveSpeed + bonus) * dt;

        // decide where to drive this frame
        Vector2 target = PickTarget(pos, playerPos, myCell, playerCell);

        Vector2 newPos = Vector2.MoveTowards(pos, target, step);

        // never leave the road
        if (!roads.IsRoadAt(newPos))
        {
            newPos = Vector2.MoveTowards(pos, CenterOf(myCell), step);
            if (!roads.IsRoadAt(newPos)) newPos = pos;
        }

        Vector2 move = newPos - pos;
        rb.MovePosition(newPos);

        if (logSpeed)
        {
            // log distance covered by each car
            if (havePrevPlayerPos) playerTravel += Vector2.Distance(playerPos, prevPlayerPos);
            prevPlayerPos = playerPos;
            havePrevPlayerPos = true;
            enemyTravel += move.magnitude;

            logTimer += dt;
            if (logTimer >= 1f)
            {
                Debug.Log("Speeds (units/sec): enemy actual " + (enemyTravel / logTimer).ToString("F1")
                    + " (set to " + (moveSpeed + bonus).ToString("F1") + "), player actual "
                    + (playerTravel / logTimer).ToString("F1"));
                logTimer = 0f; enemyTravel = 0f; playerTravel = 0f;
            }
        }

        // face the right direction
        if (move.sqrMagnitude > 0.000001f)
        {
            float targetAngle = Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg - spriteFacingAngle;
            rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, targetAngle, rotateSpeed * dt));
        }
    }

    // chooses the point to drive toward and only drive in the middle of the road
    Vector2 PickTarget(Vector2 pos, Vector2 playerPos, Vector2Int myCell, Vector2Int playerCell)
    {
        Vector2 center = CenterOf(myCell);

        // if in the same cell as the player, drive straight at them
        if (myCell == playerCell)
        {
            return LineIsClear(pos, playerPos) ? playerPos : center;
        }

        // couldn't find a route so wait in the current cell
        if (nextCell == myCell) return center;

        // distance from center line of the next cell
        Vector2Int dir = nextCell - myCell;
        Vector2 fromCenter = pos - center;
        float off = (dir.x != 0) ? fromCenter.y : fromCenter.x;

        // if not lined up yet then move to the center
        if (Mathf.Abs(off) > roads.CellSize * 0.02f) return center;

        // if lined up then move to the middle of the next cell
        return CenterOf(nextCell);
    }

    // make sure the path is on a driveable road
    bool LineIsClear(Vector2 a, Vector2 b)
    {
        for (int i = 1; i <= 4; i++)
        {
            if (!roads.IsRoadAt(Vector2.Lerp(a, b, i / 4f))) return false;
        }
        return true;
    }

    // show pathing in scene view
    void OnDrawGizmos()
    {
        if (roads == null || player == null || roads.CellSize <= 0f) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, CenterOf(nextCell));
        Gizmos.DrawWireSphere(CenterOf(nextCell), roads.CellSize * 0.15f);
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, player.position);
    }

    bool HitPlayer(Vector2 pos, Vector2 playerPos)
    {
        if (myCol != null && playerCol != null)
        {
            // works no matter what kind of Rigidbody2D the player has
            ColliderDistance2D d = myCol.Distance(playerCol);
            return d.isOverlapped || d.distance <= 0.02f;
        }
        return Vector2.Distance(pos, playerPos) < crashDistance;
    }

    Vector2 CenterOf(Vector2Int cell)
    {
        return new Vector2(cell.x, cell.y) * roads.CellSize;
    }

    // bfs on the road cells and targets the first cell on the path to the player
    Vector2Int FindNextCell(Vector2Int start, Vector2Int goal)
    {
        if (start == goal) return start;

        frontier.Clear();
        cameFrom.Clear();
        frontier.Enqueue(start);
        cameFrom[start] = start;

        Vector2Int best = start;
        int bestDist = SqrDist(start, goal);

        while (frontier.Count > 0 && cameFrom.Count < searchLimit)
        {
            Vector2Int cell = frontier.Dequeue();

            if (cell == goal) { best = goal; break; }

            int sd = SqrDist(cell, goal);
            if (sd < bestDist) { bestDist = sd; best = cell; }

            foreach (Vector2Int d in Dirs)
            {
                Vector2Int n = cell + d;
                if (cameFrom.ContainsKey(n)) continue;

                // the road must connect both ways
                if (!roads.RoadOpens(cell, d)) continue;
                if (!roads.RoadOpens(n, new Vector2Int(-d.x, -d.y))) continue;

                cameFrom[n] = cell;
                frontier.Enqueue(n);
            }
        }

        if (best == start) return start;

        Vector2Int step = best;
        while (cameFrom[step] != start) step = cameFrom[step];
        return step;
    }

    int SqrDist(Vector2Int a, Vector2Int b)
    {
        int dx = a.x - b.x;
        int dy = a.y - b.y;
        return dx * dx + dy * dy;
    }
}