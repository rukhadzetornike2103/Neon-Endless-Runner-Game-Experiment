using UnityEngine;

public class ObstacleMover : MonoBehaviour
{
    [SerializeField] float speed = 200f;

    RectTransform rt;
    RectTransform bounds; // parent (Obstacles) -> PlayArea

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        bounds = transform.parent as RectTransform ?? rt;
    }

    void Update()
    {
        // move downward in UI space
        rt.anchoredPosition -= new Vector2(0f, speed * Time.deltaTime);

        // despawn well past the bottom of the bounds
        float offY = -(bounds.rect.height * 0.6f);
        if (rt.anchoredPosition.y < offY) Destroy(gameObject);
    }
}
