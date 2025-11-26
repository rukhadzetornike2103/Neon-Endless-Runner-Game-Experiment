using UnityEngine;

public class SessionDirector : MonoBehaviour
{
    public static SessionDirector I { get; private set; }

    public string CurrentMinigamePath { get; private set; } = string.Empty;

    private void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartMinigame(string scenePath)
    {
        this.CurrentMinigamePath = scenePath;
        TransitionDirector.I.LoadScene(scenePath);
    }

    public void Restart()
    {
        if (!string.IsNullOrEmpty(this.CurrentMinigamePath))
        {
            TransitionDirector.I.LoadScene(this.CurrentMinigamePath);
        }
    }

    public void QuitToHome()
    {
        TransitionDirector.I.LoadScene("Assets/Scenes/Home.unity");
    }
}
