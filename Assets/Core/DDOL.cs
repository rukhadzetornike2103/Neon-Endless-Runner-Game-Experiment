using UnityEngine;

/// <summary>
/// Simple tag that keeps this GameObject alive across scene loads.
/// </summary>
public sealed class DDOL : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(this.gameObject);
    }
}
