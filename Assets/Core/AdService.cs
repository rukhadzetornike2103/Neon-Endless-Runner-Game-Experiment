using System;
using UnityEngine;

public class AdService : MonoBehaviour
{
    public static event Action RewardEarned;

    public void ShowRewarded()
    {
        Debug.Log("[Ads] Simulated reward +50");
        RewardEarned?.Invoke();
    }
}
