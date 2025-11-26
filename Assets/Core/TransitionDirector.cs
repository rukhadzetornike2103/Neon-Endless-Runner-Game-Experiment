using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TransitionDirector : MonoBehaviour
{
    public static TransitionDirector I { get; private set; }

    void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void LoadScene(string path)
    {
        StartCoroutine(LoadSceneRoutine(path));
    }

    private IEnumerator LoadSceneRoutine(string path)
    {
        yield return null; // tiny delay
        var sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
        yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
    }
}
