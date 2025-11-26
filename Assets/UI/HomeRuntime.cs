using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HomeRuntime : MonoBehaviour
{
    [Header("UI")]
    public Button TapToPlay;
    public TMP_Text CoinsLabel;

    [Header("Refs (auto if null)")]
    [SerializeField]
    private GameRotationDirector rotation;

    [SerializeField]
    private SaveService save;

    void Awake()
    {
        if (rotation == null)
            rotation = FindObjectOfType<GameRotationDirector>(true);
        if (save == null)
            save = FindObjectOfType<SaveService>(true);
    }

    void OnEnable()
    {
        if (CoinsLabel && save != null)
            CoinsLabel.text = "Coins: " + save.Coins;

        if (TapToPlay != null)
        {
            TapToPlay.onClick.RemoveListener(LocalStartRun);
            TapToPlay.onClick.AddListener(LocalStartRun);
        }
    }

    void OnDisable()
    {
        if (TapToPlay != null)
            TapToPlay.onClick.RemoveListener(LocalStartRun);
    }

    private void LocalStartRun()
    {
        // Ensure we have a director; create one if missing.
        if (rotation == null)
        {
            rotation = FindObjectOfType<GameRotationDirector>(true);
            if (rotation == null)
            {
                var go = new GameObject("GameRotationDirector");
                rotation = go.AddComponent<GameRotationDirector>();
                // Director should mark itself DontDestroyOnLoad in its own Awake.
            }
        }

        rotation.StartRunFromHome();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
