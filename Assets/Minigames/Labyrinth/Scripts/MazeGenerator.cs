using System.Collections.Generic;
using UnityEngine;

public class MazeGenerator : MonoBehaviour
{
    [Header("Grid")]
    public int width = 9; // use odd numbers for border walls
    public int height = 15; // portrait friendly
    public Vector2Int start = new(1, 1);
    public Vector2Int exit = new(7, 13);

    [Header("Randomization")]
    public bool useTimeSeed = true;
    public int debugSeed = 12345;

    // 0 = wall, 1 = floor
    public int[,] Cells { get; private set; }

    void Awake()
    {
        int seed = useTimeSeed ? System.Environment.TickCount : debugSeed;
        Random.InitState(seed);

        // force odd dims
        width = Mathf.Max(5, width | 1);
        height = Mathf.Max(5, height | 1);

        Cells = Generate(width, height, start, out exit);
        start = FindBottomStart(Cells, width, height); // spawn from bottom

        Debug.Log($"Maze generated. Seed={seed}, Exit=({exit.x}, {exit.y})");
    }

    int[,] Generate(int w, int h, Vector2Int startCell, out Vector2Int exitCell)
    {
        var grid = new int[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                grid[x, y] = 0;

        Vector2Int ClampOdd(Vector2Int p) =>
            new Vector2Int(Mathf.Clamp(p.x | 1, 1, w - 2), Mathf.Clamp(p.y | 1, 1, h - 2));

        startCell = ClampOdd(startCell);

        var stack = new Stack<Vector2Int>();
        stack.Push(startCell);
        grid[startCell.x, startCell.y] = 1;

        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        while (stack.Count > 0)
        {
            var c = stack.Peek();
            var options = new List<Vector2Int>();
            foreach (var d in dirs)
            {
                var n = c + d * 2;
                if (n.x > 0 && n.x < w - 1 && n.y > 0 && n.y < h - 1 && grid[n.x, n.y] == 0)
                    options.Add(n);
            }

            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            var pick = options[Random.Range(0, options.Count)];
            var between = c + (pick - c) / 2;
            grid[between.x, between.y] = 1;
            grid[pick.x, pick.y] = 1;
            stack.Push(pick);
        }

        // exit: farthest floor on the top inner row
        exitCell = startCell;
        float best = -1f;
        for (int x = 1; x < w - 1; x++)
        {
            if (grid[x, h - 2] == 1)
            {
                float d = (new Vector2(x, h - 2) - (Vector2)startCell).sqrMagnitude;
                if (d > best)
                {
                    best = d;
                    exitCell = new Vector2Int(x, h - 2);
                }
            }
        }
        return grid;
    }

    Vector2Int FindBottomStart(int[,] grid, int w, int h)
    {
        int y = 1; // just above bottom wall
        int center = w / 2;
        int bestX = -1,
            bestD = int.MaxValue;
        for (int x = 1; x < w - 1; x++)
            if (grid[x, y] == 1)
            {
                int d = Mathf.Abs(x - center);
                if (d < bestD)
                {
                    bestD = d;
                    bestX = x;
                }
            }
        return bestX >= 0 ? new Vector2Int(bestX, y) : new Vector2Int(1, 1);
    }
}