using UnityEngine;
using System.Collections.Generic;

public class RoadGridGenerator : MonoBehaviour
{
    public GameObject roadCellPrefab;   // the plain asphalt square (also sets the cell size)
    public Transform player;            // drag the Player in
    public int viewRadius = 8;          // how many cells out from the player to keep generated

    public int districtSize = 16;       // size of each independently generated chunk, in cells
    public int minBlock = 2;            // smallest grass block allowed (keep at 1 or higher)
    public int maxBlock = 4;            // blocks bigger than this always get split
    public float stopChance = 0.3f;     // chance a medium block is left alone instead of split
    public int seed = 0;                // 0 = a different random map every time you press Play

    public float backRoadChance = 0.8f; // chance an eligible block gets a back road
    public float turnChance = 0.5f;     // chance a back road is an L-shaped turn instead of straight
    public float backRoadWidth = 0.4f;  // how thick a back road is, as a fraction of a main road
    public Color backRoadColor = new Color(0.6f, 0.5f, 0.35f);  // tan, so you can tell them apart

    // center line settings
    public int dashesPerCell = 4;       // dashes along one cell's length (keep this even)
    public float dashFill = 0.5f;       // how much of each dash slot is painted (0.5 = dash and gap equal)
    public float lineThickness = 0.05f; // thickness of the center line, as a fraction of a cell
    public Color lineColor = new Color(0.95f, 0.8f, 0.2f);  // yellow

    // NEW: edge line settings
    public float edgeLineThickness = 0.03f;  // thinner than the center line, as a fraction of a cell
    public Color edgeLineColor = new Color(0.8f, 0.7f, 0.25f);  // a more muted yellow

    //Checks for spawned cell
    public event System.Action<Vector2Int> OnRoadCellSpawned;

    private const byte GRASS = 0;
    private const byte ROAD = 1;        // a main road cell
    private const byte BACK = 16;       // a back road cell is stored as BACK plus a mask of its sides

    // the four sides a back road cell can connect to
    private const int LEFT = 1;
    private const int RIGHT = 2;
    private const int UP = 4;
    private const int DOWN = 8;

    private float cellSize;
    private Dictionary<Vector2Int, GameObject> spawnedCells = new Dictionary<Vector2Int, GameObject>();
    private Dictionary<Vector2Int, byte[,]> districts = new Dictionary<Vector2Int, byte[,]>();
    private Vector2Int lastPlayerCell = new Vector2Int(int.MaxValue, int.MaxValue);

    void Start()
    {
        cellSize = roadCellPrefab.GetComponent<SpriteRenderer>().bounds.size.x;
        if (seed == 0) seed = Random.Range(1, 100000);
    }

    void Update()
    {
        Vector2Int playerCell = new Vector2Int(
            Mathf.RoundToInt(player.position.x / cellSize),
            Mathf.RoundToInt(player.position.y / cellSize));

        // only do any work when the player has moved into a new cell
        if (playerCell == lastPlayerCell) return;
        lastPlayerCell = playerCell;

        SpawnAround(playerCell);
        DespawnFarCells(playerCell);
    }

    void SpawnAround(Vector2Int center)
    {
        for (int x = center.x - viewRadius; x <= center.x + viewRadius; x++)
        {
            for (int y = center.y - viewRadius; y <= center.y + viewRadius; y++)
            {
                if (spawnedCells.ContainsKey(new Vector2Int(x, y))) continue;

                byte type = GetCell(x, y);
                if (type == GRASS) continue;

                if (type == ROAD) SpawnRoadCell(x, y);
                else SpawnBackRoadCell(x, y, type - BACK);
            }
        }
    }

    // CHANGED: a road cell now also gets edge lines on every side that borders grass
    void SpawnRoadCell(int x, int y)
    {
        // an empty parent holds everything, so destroying it later removes all the pieces at once
        GameObject cell = new GameObject("Road");
        cell.transform.SetParent(transform);
        cell.transform.position = new Vector3(x * cellSize, y * cellSize, 0f);

        // the asphalt square
        GameObject asphalt = Instantiate(roadCellPrefab, cell.transform);
        asphalt.transform.localPosition = Vector3.zero;

        // look at what's on each of the four sides (grass, main road, or back road)
        byte up = GetCell(x, y + 1);
        byte down = GetCell(x, y - 1);
        byte left = GetCell(x - 1, y);
        byte right = GetCell(x + 1, y);

        // count how many sides continue as main road
        int roadNeighbors = 0;
        if (up == ROAD) roadNeighbors++;
        if (down == ROAD) roadNeighbors++;
        if (left == ROAD) roadNeighbors++;
        if (right == ROAD) roadNeighbors++;

        // CHANGED: only main roads make a junction, so back roads no longer leave a gap
        bool isJunction = roadNeighbors >= 3;

        // center dashes: only drawn in cells that aren't junctions
        if (!isJunction)
        {
            if (up == ROAD) AddDashes(cell.transform, new Vector2(0f, 1f));
            if (down == ROAD) AddDashes(cell.transform, new Vector2(0f, -1f));
            if (left == ROAD) AddDashes(cell.transform, new Vector2(-1f, 0f));
            if (right == ROAD) AddDashes(cell.transform, new Vector2(1f, 0f));
        }

        // edge lines along each side that isn't continuing into more main road
        AddEdgeLine(cell.transform, up, new Vector2(0f, 1f));
        AddEdgeLine(cell.transform, down, new Vector2(0f, -1f));
        AddEdgeLine(cell.transform, left, new Vector2(-1f, 0f));
        AddEdgeLine(cell.transform, right, new Vector2(1f, 0f));

        spawnedCells.Add(new Vector2Int(x, y), cell);
        //signal to event detector
        OnRoadCellSpawned?.Invoke(new Vector2Int(x, y));
    }

    // NEW: draws the solid line along one side of a cell, given what's on the other side of that edge
    void AddEdgeLine(Transform parent, byte neighbor, Vector2 side)
    {
        // the road continues into the next cell, so there's no edge here
        if (neighbor == ROAD) return;

        float thickness = cellSize * edgeLineThickness;
        float offset = cellSize * 0.5f - thickness * 0.5f;   // pushes the line flush against the cell's edge

        if (neighbor == GRASS)
        {
            // grass on the other side: one line the full length of the edge
            AddEdgeSegment(parent, side, offset, 0f, cellSize, thickness);
        }
        else
        {
            // a back road joins here, so leave a gap exactly as wide as the back road
            float segmentLength = cellSize * (1f - backRoadWidth) * 0.5f;
            float center = cellSize * 0.5f - segmentLength * 0.5f;
            AddEdgeSegment(parent, side, offset, -center, segmentLength, thickness);
            AddEdgeSegment(parent, side, offset, center, segmentLength, thickness);
        }
    }

    // NEW: one straight piece of edge line
    // 'along' is how far it sits from the middle of the edge, 'length' is how long it is
    void AddEdgeSegment(Transform parent, Vector2 side, float offset, float along, float length, float thickness)
    {
        bool runsHorizontally = side.y != 0f;   // the top and bottom edges run left-right

        Vector3 localPos;
        Vector2 size;
        if (runsHorizontally)
        {
            localPos = new Vector3(along, side.y * offset, 0f);
            size = new Vector2(length, thickness);
        }
        else
        {
            localPos = new Vector3(side.x * offset, along, 0f);
            size = new Vector2(thickness, length);
        }

        AddLinePiece(parent, localPos, size, edgeLineColor);
    }

    // draws the dashes along one half of a cell, from the center out to the edge
    void AddDashes(Transform parent, Vector2 direction)
    {
        int perArm = Mathf.Max(1, dashesPerCell / 2);       // dashes on this half of the cell
        float slot = cellSize / (perArm * 2);               // length of one dash slot (a dash plus its gap)
        float dashLength = slot * dashFill;
        float thickness = cellSize * lineThickness;
        bool horizontal = direction.x != 0f;

        for (int i = 0; i < perArm; i++)
        {
            // each dash is centered in its slot, so the pattern stays even across cell borders
            float distance = (i + 0.5f) * slot;
            Vector3 localPos = new Vector3(direction.x * distance, direction.y * distance, 0f);
            Vector2 size = horizontal ? new Vector2(dashLength, thickness) : new Vector2(thickness, dashLength);

            AddLinePiece(parent, localPos, size, lineColor);
        }
    }

    // CHANGED: now takes a color, so dashes and edge lines can look different
    void AddLinePiece(Transform parent, Vector3 localPos, Vector2 worldSize, Color color)
    {
        GameObject piece = Instantiate(roadCellPrefab, parent);
        piece.transform.localPosition = localPos;

        // the prefab at its own scale is exactly one cell wide, so scale it by (wanted size / cell size)
        Vector3 s = roadCellPrefab.transform.localScale;
        piece.transform.localScale = new Vector3(s.x * worldSize.x / cellSize, s.y * worldSize.y / cellSize, s.z);

        SpriteRenderer sr = piece.GetComponent<SpriteRenderer>();
        sr.color = color;
        sr.sortingOrder = roadCellPrefab.GetComponent<SpriteRenderer>().sortingOrder + 1;   // draw above the asphalt
    }

    // builds one back road cell out of a center square plus an arm for each connected side
    void SpawnBackRoadCell(int x, int y, int mask)
    {
        // an empty parent object holds the pieces, so destroying it later removes them all at once
        GameObject cell = new GameObject("BackRoad");
        cell.transform.SetParent(transform);
        cell.transform.position = new Vector3(x * cellSize, y * cellSize, 0f);

        Vector3 s = roadCellPrefab.transform.localScale;
        float t = backRoadWidth;
        float quarter = cellSize * 0.25f;

        // the center square fills the middle, which is what makes corners look solid
        AddBackRoadPiece(cell.transform, Vector3.zero, new Vector3(s.x * t, s.y * t, s.z));

        // each connected side gets a half-length arm reaching from the center to the cell's edge
        if ((mask & LEFT) != 0)  AddBackRoadPiece(cell.transform, new Vector3(-quarter, 0f, 0f), new Vector3(s.x * 0.5f, s.y * t, s.z));
        if ((mask & RIGHT) != 0) AddBackRoadPiece(cell.transform, new Vector3(quarter, 0f, 0f),  new Vector3(s.x * 0.5f, s.y * t, s.z));
        if ((mask & UP) != 0)    AddBackRoadPiece(cell.transform, new Vector3(0f, quarter, 0f),  new Vector3(s.x * t, s.y * 0.5f, s.z));
        if ((mask & DOWN) != 0)  AddBackRoadPiece(cell.transform, new Vector3(0f, -quarter, 0f), new Vector3(s.x * t, s.y * 0.5f, s.z));

        spawnedCells.Add(new Vector2Int(x, y), cell);
    }

    // makes one tan rectangle (a copy of the road prefab, resized) inside a back road cell
    void AddBackRoadPiece(Transform parent, Vector3 localPos, Vector3 localScale)
    {
        GameObject piece = Instantiate(roadCellPrefab, parent);
        piece.transform.localPosition = localPos;
        piece.transform.localScale = localScale;
        piece.GetComponent<SpriteRenderer>().color = backRoadColor;
    }

    void DespawnFarCells(Vector2Int center)
    {
        // collect first, delete second: you can't change a Dictionary while looping over it
        List<Vector2Int> toRemove = new List<Vector2Int>();

        foreach (var pair in spawnedCells)
        {
            int dx = Mathf.Abs(pair.Key.x - center.x);
            int dy = Mathf.Abs(pair.Key.y - center.y);

            if (dx > viewRadius + 2 || dy > viewRadius + 2)
            {
                toRemove.Add(pair.Key);
            }
        }

        foreach (Vector2Int cell in toRemove)
        {
            Destroy(spawnedCells[cell]);
            spawnedCells.Remove(cell);
        }
    }

    // what kind of cell is at (x, y)?
    byte GetCell(int x, int y)
    {
        // which district is this cell in? (float division so negative cells work correctly)
        int dx = Mathf.FloorToInt((float)x / districtSize);
        int dy = Mathf.FloorToInt((float)y / districtSize);
        Vector2Int key = new Vector2Int(dx, dy);

        // build this district the first time anyone asks about it
        if (!districts.ContainsKey(key))
        {
            districts[key] = BuildDistrict(dx, dy);
        }

        // convert to a position inside the district, then look it up
        return districts[key][x - dx * districtSize, y - dy * districtSize];
    }

    byte[,] BuildDistrict(int dx, int dy)
    {
        byte[,] cells = new byte[districtSize, districtSize];

        // a random generator that is unique to this district
        System.Random rng = new System.Random(seed + dx * 73856093 + dy * 19349663);

        // the left column and bottom row are always road, which connects neighboring districts
        for (int i = 0; i < districtSize; i++)
        {
            cells[0, i] = ROAD;
            cells[i, 0] = ROAD;
        }

        // pass 1: split the district into blocks, and remember the leftover grass blocks
        List<RectInt> blocks = new List<RectInt>();
        Subdivide(cells, 1, 1, districtSize - 1, districtSize - 1, rng, blocks);

        // pass 2: carve thin back roads through some of those blocks
        AddBackRoads(cells, blocks, rng);

        return cells;
    }

    // draw one road through a rectangle, then call itself on the two halves
    void Subdivide(byte[,] cells, int xMin, int yMin, int xMax, int yMax, System.Random rng, List<RectInt> blocks)
    {
        int w = xMax - xMin + 1;   // block width in cells
        int h = yMax - yMin + 1;   // block height in cells

        // a road needs minBlock cells of grass on each side, so this is the smallest splittable size
        bool canSplitX = w >= 2 * minBlock + 1;
        bool canSplitY = h >= 2 * minBlock + 1;
        if (!canSplitX && !canSplitY)
        {
            blocks.Add(new RectInt(xMin, yMin, w, h));   // too small to split, so it's a finished block
            return;
        }

        // medium blocks sometimes get left alone, which gives the varied block sizes
        bool tooBig = w > maxBlock || h > maxBlock;
        if (!tooBig && rng.NextDouble() < stopChance)
        {
            blocks.Add(new RectInt(xMin, yMin, w, h));   // left alone on purpose, also a finished block
            return;
        }

        // split across the longer side (a coin flip if it's a square)
        bool splitVertically = canSplitX && (!canSplitY || w > h || (w == h && rng.Next(2) == 0));

        if (splitVertically)
        {
            int x = rng.Next(xMin + minBlock, xMax - minBlock + 1);   // random column for the new road
            for (int y = yMin; y <= yMax; y++) cells[x, y] = ROAD;

            Subdivide(cells, xMin, yMin, x - 1, yMax, rng, blocks);   // left piece
            Subdivide(cells, x + 1, yMin, xMax, yMax, rng, blocks);   // right piece
        }
        else
        {
            int y = rng.Next(yMin + minBlock, yMax - minBlock + 1);   // random row for the new road
            for (int x = xMin; x <= xMax; x++) cells[x, y] = ROAD;

            Subdivide(cells, xMin, yMin, xMax, y - 1, rng, blocks);   // bottom piece
            Subdivide(cells, xMin, y + 1, xMax, yMax, rng, blocks);   // top piece
        }
    }

    // carves back roads, remembering which rows and columns are taken so they don't line up
    void AddBackRoads(byte[,] cells, List<RectInt> blocks, System.Random rng)
    {
        // rows and columns that already have a back road in this district
        HashSet<int> usedRows = new HashSet<int>();
        HashSet<int> usedCols = new HashSet<int>();

        foreach (RectInt block in blocks)
        {
            int x0 = block.xMin;       // first column of the block
            int x1 = block.xMax - 1;   // last column (RectInt's xMax is one past the end)
            int y0 = block.yMin;       // first row
            int y1 = block.yMax - 1;   // last row

            // a horizontal road needs a row with grass above and below it, so the block must be 3+ tall
            // a vertical road needs grass on both sides, so the block must be 3+ wide
            bool canRunHorizontal = block.height >= 3;
            bool canRunVertical = block.width >= 3;
            if (!canRunHorizontal && !canRunVertical) continue;

            // not every eligible block gets one
            if (rng.NextDouble() > backRoadChance) continue;

            // a turn needs room in both directions
            bool makeTurn = canRunHorizontal && canRunVertical && rng.NextDouble() < turnChance;

            if (makeTurn)
            {
                CarveTurn(cells, x0, x1, y0, y1, rng, usedRows, usedCols);
            }
            else
            {
                bool horizontal = canRunHorizontal && (!canRunVertical || rng.Next(2) == 0);

                if (horizontal)
                {
                    int row = PickUnused(y0 + 1, y1 - 1, usedRows, rng);
                    usedRows.Add(row);
                    for (int x = x0; x <= x1; x++) SetBack(cells, x, row, LEFT | RIGHT);
                }
                else
                {
                    int col = PickUnused(x0 + 1, x1 - 1, usedCols, rng);
                    usedCols.Add(col);
                    for (int y = y0; y <= y1; y++) SetBack(cells, col, y, UP | DOWN);
                }
            }
        }
    }

    // picks a random whole number from min to max (inclusive), preferring ones not in 'used'
    int PickUnused(int min, int max, HashSet<int> used, System.Random rng)
    {
        List<int> fresh = new List<int>();
        for (int i = min; i <= max; i++)
        {
            if (!used.Contains(i)) fresh.Add(i);
        }

        if (fresh.Count > 0) return fresh[rng.Next(fresh.Count)];

        // every option is already taken, so repeat one rather than skipping the road
        return rng.Next(min, max + 1);
    }

    // an L-shaped road with one horizontal arm and one vertical arm meeting at a corner
    void CarveTurn(byte[,] cells, int x0, int x1, int y0, int y1, System.Random rng, HashSet<int> usedRows, HashSet<int> usedCols)
    {
        // the corner sits somewhere inside the block, never on its edge
        int cornerX = PickUnused(x0 + 1, x1 - 1, usedCols, rng);
        int cornerY = PickUnused(y0 + 1, y1 - 1, usedRows, rng);
        usedCols.Add(cornerX);
        usedRows.Add(cornerY);

        bool horizontalArmGoesLeft = rng.Next(2) == 0;   // does the horizontal arm reach the left or right side?
        bool verticalArmGoesUp = rng.Next(2) == 0;       // does the vertical arm reach the top or bottom?

        // horizontal arm: from the corner out to the block's side
        int hStart = horizontalArmGoesLeft ? x0 : cornerX + 1;
        int hEnd = horizontalArmGoesLeft ? cornerX - 1 : x1;
        for (int x = hStart; x <= hEnd; x++) SetBack(cells, x, cornerY, LEFT | RIGHT);

        // vertical arm: from the corner out to the block's top or bottom
        int vStart = verticalArmGoesUp ? cornerY + 1 : y0;
        int vEnd = verticalArmGoesUp ? y1 : cornerY - 1;
        for (int y = vStart; y <= vEnd; y++) SetBack(cells, cornerX, y, UP | DOWN);

        // the corner cell only connects toward the two arms
        int cornerMask = (horizontalArmGoesLeft ? LEFT : RIGHT) | (verticalArmGoesUp ? UP : DOWN);
        SetBack(cells, cornerX, cornerY, cornerMask);
    }

    // marks a cell as a back road that connects to the given sides
    void SetBack(byte[,] cells, int x, int y, int mask)
    {
        cells[x, y] = (byte)(BACK + mask);
    }

    // ---- questions the lane movement script can ask about the road ----

    public float CellSize { get { return cellSize; } }

    // which grid cell is this world position in?
    public Vector2Int CellOf(Vector2 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.y / cellSize));
    }

    public bool IsMainRoad(Vector2Int cell)
    {
        return GetCell(cell.x, cell.y) == ROAD;
    }

    public bool IsBackRoad(Vector2Int cell)
    {
        return GetCell(cell.x, cell.y) >= BACK;
    }

    // is this exact point on drivable road?
    public bool IsRoadAt(Vector2 worldPos)
    {
        Vector2Int cell = CellOf(worldPos);
        byte type = GetCell(cell.x, cell.y);

        if (type == GRASS) return false;
        if (type == ROAD) return true;   // a main road cell is drivable everywhere

        // a back road cell is only drivable inside its thin strip
        int mask = type - BACK;
        float lx = worldPos.x / cellSize - cell.x;   // position inside the cell, from -0.5 to 0.5
        float ly = worldPos.y / cellSize - cell.y;
        float w = backRoadWidth * 0.5f;              // half the strip's thickness

        if (Mathf.Abs(lx) <= w && Mathf.Abs(ly) <= w) return true;                    // center square
        if ((mask & LEFT) != 0 && lx <= 0f && Mathf.Abs(ly) <= w) return true;        // left arm
        if ((mask & RIGHT) != 0 && lx >= 0f && Mathf.Abs(ly) <= w) return true;       // right arm
        if ((mask & UP) != 0 && ly >= 0f && Mathf.Abs(lx) <= w) return true;          // up arm
        if ((mask & DOWN) != 0 && ly <= 0f && Mathf.Abs(lx) <= w) return true;        // down arm
        return false;
    }

    // does the road in this cell branch off toward direction d? (so a turn that way is possible)
    public bool RoadOpens(Vector2Int cell, Vector2Int d)
    {
        byte here = GetCell(cell.x, cell.y);
        if (here == GRASS) return false;

        // a back road cell only opens toward the sides its arms reach
        if (here >= BACK) return ((here - BACK) & SideBit(d)) != 0;

        // a main road cell opens toward another main road...
        byte next = GetCell(cell.x + d.x, cell.y + d.y);
        if (next == ROAD) return true;

        // ...or toward a back road whose arm points back at us
        if (next >= BACK)
        {
            int armBackAtUs = SideBit(new Vector2Int(-d.x, -d.y));
            return ((next - BACK) & armBackAtUs) != 0;
        }
        return false;
    }

    // turns a direction into the matching side flag (LEFT, RIGHT, UP, or DOWN)
    int SideBit(Vector2Int d)
    {
        if (d.x < 0) return LEFT;
        if (d.x > 0) return RIGHT;
        if (d.y > 0) return UP;
        return DOWN;
    }

}