using UnityEngine;

public class InputRouter : MonoBehaviour
{
    public static bool Paused { get; private set; }

    public static void SetPaused(bool v)
    {
        Paused = v;
        Time.timeScale = v ? 0f : 1f;
    }
}
