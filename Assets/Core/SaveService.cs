using UnityEngine;

public class SaveService : MonoBehaviour
{
    const string CoinsKey = "coins",
        LevelKey = "level";
    public int Coins
    {
        get => PlayerPrefs.GetInt(CoinsKey, 0);
        set
        {
            PlayerPrefs.SetInt(CoinsKey, value);
            PlayerPrefs.Save();
        }
    }
    public int Level
    {
        get => PlayerPrefs.GetInt(LevelKey, 1);
        set
        {
            PlayerPrefs.SetInt(LevelKey, value);
            PlayerPrefs.Save();
        }
    }
}
