using System.Collections.Generic;

public static class RunMeta
{
    // In-memory visit counters for minis during the app session.
    static readonly Dictionary<string, int> visits = new();

    /// <summary>Increment visit count and return the new value (1 on first visit).</summary>
    public static int IncrementVisit(string mini)
    {
        if (string.IsNullOrEmpty(mini)) return 0;
        if (!visits.TryGetValue(mini, out var c)) c = 0;
        c++;
        visits[mini] = c;
        return c;
    }

    /// <summary>Get current visit count (0 if never visited).</summary>
    public static int GetVisit(string mini)
        => string.IsNullOrEmpty(mini) ? 0 : (visits.TryGetValue(mini, out var c) ? c : 0);

    /// <summary>Reset a mini’s visit counter to 0 (next visit becomes Cycle 1).</summary>
    public static void Reset(string mini)
    {
        if (string.IsNullOrEmpty(mini)) return;
        visits[mini] = 0;
    }

    /// <summary>Clear all visit counters.</summary>
    public static void ResetAll() => visits.Clear();
}
