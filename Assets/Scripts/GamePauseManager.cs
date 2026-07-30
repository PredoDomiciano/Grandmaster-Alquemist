using System;
using System.Collections.Generic;
using UnityEngine;

public class GamePauseManager : MonoBehaviour
{
    public static GamePauseManager Instance { get; private set; }

    private readonly HashSet<string> pauseReasons = new HashSet<string>();

    public event Action<bool> OnPauseStateChanged;

    public bool IsPaused => pauseReasons.Count > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ApplyPauseState();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    public void RequestPause(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        bool wasPaused = IsPaused;
        pauseReasons.Add(reason);

        if (wasPaused != IsPaused)
        {
            ApplyPauseState();
        }
    }

    public void ReleasePause(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        bool wasPaused = IsPaused;
        pauseReasons.Remove(reason);

        if (wasPaused != IsPaused)
        {
            ApplyPauseState();
        }
    }

    public void SetPaused(string reason, bool paused)
    {
        if (paused)
        {
            RequestPause(reason);
        }
        else
        {
            ReleasePause(reason);
        }
    }

    public void ClearAllPauses()
    {
        if (!IsPaused)
        {
            return;
        }

        pauseReasons.Clear();
        ApplyPauseState();
    }

    private void ApplyPauseState()
    {
        Time.timeScale = IsPaused ? 0f : 1f;
        OnPauseStateChanged?.Invoke(IsPaused);
    }
}
