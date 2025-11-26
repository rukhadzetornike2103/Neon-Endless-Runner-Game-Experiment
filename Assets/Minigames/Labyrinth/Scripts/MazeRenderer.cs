using UnityEngine;

public class MazeRenderer : MonoBehaviour
{
    [Header("Style")]
    [Range(0.55f, 0.95f)]
    public float corridorFill = 0.78f; // disc radius vs cell

    [Range(0.02f, 0.20f)]
    public float wallGap = 0.08f; // empty rim to feel like walls
    public Color boardColor = new(0.01f, 0.07f, 0.14f, 1f); // background
    public Color laneColor = new(0.05f, 0.93f, 1f, 1f); // core
    public Color glowColor = new(0.05f, 0.93f, 1f, 0.16f); // outer bloom
    public Color exitColor = new(0.2f, 1f, 0.45f, 1f);

    [Header("Fit")]
    public float targetScreenHeight = 16f;

    public static float CellSize { get; private set; }
    public static Vector2 Origin { get; private set; }

    Material _mat;

    void Awake()
    {
        var sh =
            Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
            ?? Shader.Find("Sprites/Default")
            ?? Shader.Find("Unlit/Color");
        _mat = new Material(sh);
    }

    void Start()
    {
        var gen = FindObjectOfType<MazeGenerator>();
        var grid = gen.Cells;
        int w = gen.width,
            h = gen.height;

        CellSize = targetScreenHeight / h;
        Origin = new Vector2(-w * 0.5f + 0.5f, -h * 0.5f + 0.5f) * CellSize;

        // camera
        var cam = Camera.main;
        if (cam)
        {
            cam.orthographic = true;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.orthographicSize = (h * CellSize * 0.5f) + 0.8f;
            cam.cullingMask = ~0; // Everything
        }

        // clear
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        // board
        NewQuad(
            "BoardBG",
            Vector2.zero,
            (w * CellSize) + CellSize,
            (h * CellSize) + CellSize,
            boardColor,
            -10
        );

        // PREP
        float rCore = CellSize * corridorFill * 0.5f;
        float rGlow = rCore * 1.9f;
        float stripW = rCore * 2f;
        float inset = Mathf.Max(wallGap * CellSize, CellSize * 0.02f);

        // render each floor cell as a disc + connectors → smooth rounded corridors
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (grid[x, y] != 1)
                continue;
            Vector2 c = Origin + new Vector2(x * CellSize, y * CellSize);

            // core disc
            NewDisc($"D_{x}_{y}", c, rCore, laneColor, 0);
            // soft glow ring
            NewDisc($"G_{x}_{y}", c, rGlow, glowColor, -1);

            // connectors (rects) to 4-neighbors to create continuous lanes
            TryConnector(grid, x, y, 1, 0, c, stripW, inset, laneColor);
            TryConnector(grid, x, y, -1, 0, c, stripW, inset, laneColor);
            TryConnector(grid, x, y, 0, 1, c, stripW, inset, laneColor);
            TryConnector(grid, x, y, 0, -1, c, stripW, inset, laneColor);
        }

        // Exit tile (rounded square)
        {
            Vector2 pos = Origin + new Vector2(gen.exit.x * CellSize, gen.exit.y * CellSize);
            var e = NewQuad("Exit", pos, stripW + rCore, stripW + rCore, exitColor, 5);
            e.tag = "Finish";
            e.AddComponent<Pulse>().Init(0.9f, 1.05f, 1.2f);
        }
    }

    void TryConnector(
        int[,] grid,
        int x,
        int y,
        int dx,
        int dy,
        Vector2 c,
        float stripW,
        float inset,
        Color col
    )
    {
        int nx = x + dx,
            ny = y + dy;
        if (nx < 0 || ny < 0 || nx >= grid.GetLength(0) || ny >= grid.GetLength(1))
            return;
        if (grid[nx, ny] != 1)
            return;

        Vector2 n = c + new Vector2(dx * CellSize, dy * CellSize);
        Vector2 mid = (c + n) * 0.5f;
        float length = Vector2.Distance(c, n) - inset;
        if (dx != 0)
            NewQuad($"H_{x}_{y}_{dx}", mid, length, stripW, col, 0);
        else
            NewQuad($"V_{x}_{y}_{dy}", mid, stripW, length, col, 0);

        // light bleed
        Color glow = new Color(col.r, col.g, col.b, 0.12f);
        if (dx != 0)
            NewQuad($"HG_{x}_{y}_{dx}", mid, length * 1.08f, stripW * 1.55f, glow, -1);
        else
            NewQuad($"VG_{x}_{y}_{dy}", mid, stripW * 1.55f, length * 1.08f, glow, -1);
    }

    // helpers
    GameObject NewQuad(
        string name,
        Vector2 localPos,
        float width,
        float height,
        Color color,
        int order
    )
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1f
        );
        sr.material = _mat;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = order;
        sr.color = color;
        go.transform.localScale = new Vector3(width, height, 1f);
        return go;
    }

    GameObject NewDisc(string name, Vector2 localPos, float radius, Color color, int order)
    {
        var go = NewQuad(name, localPos, radius * 2f, radius * 2f, color, order);
        // make it circular by using a masked quad via scale + shader pixel alpha (whiteTexture works fine; circle illusion from overlaps)
        go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        go.GetComponent<SpriteRenderer>().drawMode = SpriteDrawMode.Sliced; // keeps soft edges when scaled
        return go;
    }
}

/// <summary>Simple pulsing scale for exit.</summary>
public class Pulse : MonoBehaviour
{
    float a,
        b,
        speed,
        t;

    public void Init(float min, float max, float cyclesPerSec)
    {
        a = min;
        b = max;
        speed = cyclesPerSec * Mathf.PI * 2f;
    }

    void Update()
    {
        t += Time.deltaTime * speed;
        float s = Mathf.Lerp(a, b, (Mathf.Sin(t) + 1f) * 0.5f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
