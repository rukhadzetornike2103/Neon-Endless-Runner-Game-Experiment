using System.Linq;
using System.Reflection;
using UnityEngine;

[DisallowMultipleComponent]
public class UA_SpawnEdgeFix : MonoBehaviour
{
    [Tooltip("Drag your spawner MonoBehaviour here (optional).")]
    public MonoBehaviour spawner;
    [Range(0f, 0.2f)] public float xMarginViewport = 0.04f;

    Camera cam; float leftX, rightX;
    readonly string[] minNames = { "minX","xMin","leftBound","leftX","spawnMinX" };
    readonly string[] maxNames = { "maxX","xMax","rightBound","rightX","spawnMaxX" };

    void Awake()
    {
        cam = Camera.main;
        if (!spawner)
            spawner = FindObjectsOfType<MonoBehaviour>()
                .FirstOrDefault(m => m && m.GetType().Name.ToLower().Contains("spawn"));
    }

    void Start() { ComputeEdges(); Apply(); }
    void OnEnable() { Apply(); }
    void Update() { Apply(); }

    void ComputeEdges()
    {
        if (!cam) return;
        float z = 0f;
        var left  = cam.ViewportToWorldPoint(new Vector3(xMarginViewport, 0.5f, z));
        var right = cam.ViewportToWorldPoint(new Vector3(1f - xMarginViewport, 0.5f, z));
        leftX = left.x; rightX = right.x;
    }

    void Apply()
    {
        if (!spawner) return;
        TrySetFloat(spawner, minNames, leftX);
        TrySetFloat(spawner, maxNames, rightX);
    }

    static bool TrySetFloat(object target, string[] names, float value)
    {
        var t = target.GetType();
        foreach (var n in names)
        {
            var f = t.GetField(n, BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
            if (f != null && f.FieldType == typeof(float)) { f.SetValue(target, value); return true; }
            var p = t.GetProperty(n, BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
            if (p != null && p.CanWrite && p.PropertyType == typeof(float)) { p.SetValue(target, value); return true; }
        }
        return false;
    }
}
