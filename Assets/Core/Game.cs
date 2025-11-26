using UnityEngine;

public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    [Header("Performance")]
    [Tooltip("Desired target frame rate for the game. Common: 60 for mobile.")]
    [SerializeField] private int targetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("_Game");
        go.AddComponent<Game>();
        Object.DontDestroyOnLoad(go);
        go.AddComponent<SessionDirector>();
        go.AddComponent<TransitionDirector>();
        go.AddComponent<InputRouter>();
        go.AddComponent<SaveService>();
        go.AddComponent<AdService>(); // stub
    }

    void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);

        // Performance setup
        if (targetFrameRate > 0)
            Application.targetFrameRate = targetFrameRate;

        // Let Application.targetFrameRate drive; useful for mobile.
        QualitySettings.vSyncCount = 0;
    }
}
