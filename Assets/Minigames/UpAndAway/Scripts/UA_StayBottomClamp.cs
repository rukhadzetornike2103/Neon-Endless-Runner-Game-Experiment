using UnityEngine;

[DisallowMultipleComponent]
public class UA_StayBottomClamp : MonoBehaviour
{
    [Range(0.02f, 0.25f)] public float bottomViewportY = 0.12f;
    [Range(0f, 0.2f)]     public float xMarginViewport  = 0.04f;
    public bool lockY = true;
    Camera cam;

    void Awake() => cam = Camera.main;

    void LateUpdate()
    {
        if (!cam) return;
        var vp = cam.WorldToViewportPoint(transform.position);
        if (lockY) vp.y = bottomViewportY;
        vp.x = Mathf.Clamp(vp.x, xMarginViewport, 1f - xMarginViewport);
        // preserve original depth
        transform.position = cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, vp.z));
    }
}
