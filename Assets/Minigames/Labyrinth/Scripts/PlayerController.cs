// <copyright file="PlayerController.cs" company="Neon Mini-Arcade">
// Copyright (c) Neon Mini-Arcade. All rights reserved.
// </copyright>

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Maze player: swipe to glide cell-by-cell until a wall; on exit → global countdown → next mini.
/// </summary>
[DisallowMultipleComponent]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float swipeMinPixels = 20f;

    // Maze refs/state
    private MazeGenerator gen;
    [SerializeField] private float cellSize = 1f;
    private Vector2 origin;
    private bool moving;
    private Vector2 pointerDown;

    private void Awake()
    {
        // Find generator (works across Unity versions)
#if UNITY_2023_1_OR_NEWER
        gen = Object.FindFirstObjectByType<MazeGenerator>(FindObjectsInactive.Include);
#else
        gen = FindObjectOfType<MazeGenerator>(true);
#endif
    }

    /// <summary>Set up sprite, cache maze, compute world origin, place at spawn.</summary>
    private void Start()
    {
        if (!ValidateGenerator()) return;

        int w = gen.width;
        int h = gen.height;

        origin = new Vector2(((-w * 0.5f) + 0.5f), ((-h * 0.5f) + 0.5f));

        // Visual
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        // Use URP unlit if available; otherwise default material is fine
        var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlit != null) sr.material = new Material(unlit);

        transform.localScale = Vector3.one * cellSize * 0.9f; // slightly smaller than a tile
        sr.sortingOrder = 10;
        sr.color = Color.white;

        // Spawn at bottom start
        Vector2 spawn = CellToWorld(gen.start);
        transform.position = new Vector3(spawn.x, spawn.y, 0f);
    }

    private bool ValidateGenerator()
    {
        if (gen != null) return true;

        Debug.LogWarning("[PlayerController] MazeGenerator not found. Returning to Home.");
        SafeGoHome();
        return false;
    }

    /// <summary>Reads swipe (mouse in editor/standalone, touch on device) and issues moves.</summary>
    private void Update()
    {
        if (moving || gen == null) return;

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButtonDown(0))
        {
            pointerDown = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            TrySwipe((Vector2)Input.mousePosition - pointerDown);
        }
#else
        if (Input.touchCount == 0) return;

        Touch t = Input.GetTouch(0);
        if (t.phase == TouchPhase.Began)
            pointerDown = t.position;
        else if (t.phase == TouchPhase.Ended)
            TrySwipe(t.position - pointerDown);
#endif
    }

    /// <summary>Interprets swipe as a cardinal direction and slides until a wall.</summary>
    private void TrySwipe(Vector2 delta)
    {
        if (delta.magnitude < swipeMinPixels) return;

        Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
            ? (delta.x > 0f ? Vector2Int.right : Vector2Int.left)
            : (delta.y > 0f ? Vector2Int.up : Vector2Int.down);

        int w = gen.width;
        int h = gen.height;
        var cells = gen.Cells;

        Vector2Int cell = WorldToCell(transform.position);
        Vector2Int next = cell + dir;

        // slide while in-bounds and passable (cell value == 1)
        while (InBounds(next, w, h) && cells[next.x, next.y] == 1)
        {
            cell = next;
            next += dir;
        }

        // allow stepping into exit from adjacent tile
        if (cell != gen.exit && gen.exit == cell + dir && InBounds(gen.exit, w, h))
            cell = gen.exit;

        StartCoroutine(MoveTo(CellToWorld(cell)));
    }

    /// <summary>Tween to target cell; when at exit, trigger rotation countdown.</summary>
    private IEnumerator MoveTo(Vector2 target)
    {
        moving = true;
        while ((Vector2)transform.position != target)
        {
            transform.position = Vector2.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
            yield return null;
        }
        moving = false;

        if (WorldToCell(transform.position) == gen.exit)
        {
            // Try to trigger global countdown; otherwise return Home
#if UNITY_2023_1_OR_NEWER
            var director = Object.FindFirstObjectByType<GameRotationDirector>(FindObjectsInactive.Include);
#else
            var director = FindObjectOfType<GameRotationDirector>(true);
#endif
            if (director != null)
                director.TriggerCountdownToNext(SceneManager.GetActiveScene().name);
            else
                SafeGoHome();
        }
    }

    // ---- Helpers ----
    private void SafeGoHome()
    {
        // Avoid recursive loads if already on Home
        var home = "Home";
        if (SceneManager.GetActiveScene().name != home)
            SceneManager.LoadScene(home, LoadSceneMode.Single);
    }

    private Vector2 CellToWorld(Vector2Int c) => origin + (new Vector2(c.x, c.y) * cellSize);

    private Vector2Int WorldToCell(Vector2 wpos)
    {
        Vector2 local = (wpos - origin) / cellSize;
        return new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.y));
    }

    private bool InBounds(Vector2Int c, int w, int h) => c.x >= 0 && c.x < w && c.y >= 0 && c.y < h;
}
