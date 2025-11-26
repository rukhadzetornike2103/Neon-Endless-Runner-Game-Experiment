using UnityEngine;

public interface IMinigame
{
    void StartGame();
    void PauseGame(bool paused);
    void EndGame(bool success);
}

public abstract class MinigameBase : MonoBehaviour, IMinigame
{
    public bool IsRunning { get; private set; }

    public virtual void StartGame()
    {
        IsRunning = true;
        InputRouter.SetPaused(false);
        OnGameStart();
    }

    public virtual void PauseGame(bool paused)
    {
        InputRouter.SetPaused(paused);
        OnPauseChanged(paused);
    }

    public virtual void EndGame(bool success)
    {
        IsRunning = false;
        InputRouter.SetPaused(true);
        OnGameEnd(success);
    }

    // Hooks for child classes
    protected virtual void OnGameStart() { }

    protected virtual void OnPauseChanged(bool paused) { }

    protected virtual void OnGameEnd(bool success) { }
}
