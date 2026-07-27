using System;
using UnityEngine;

/// <summary>
/// Singleton race clock. Starts when the robot touches the start line,
/// stops when it has fully cleared the goal line.
/// </summary>
public class RaceTimer : MonoBehaviour
{
    public static RaceTimer Instance { get; private set; }

    public event Action OnStart;
    public event Action OnStop;

    public bool IsRunning { get; private set; }
    public bool HasFinished { get; private set; }
    public bool Invalidated { get; private set; }
    public string InvalidReason { get; private set; }

    float startTime;
    float elapsed;

    void Awake()
    {
        Instance = this;
    }

    public float ElapsedTime => elapsed;

    void Update()
    {
        if (IsRunning)
            elapsed = Time.time - startTime;
    }

    public void StartTimer()
    {
        if (IsRunning || HasFinished) return;
        IsRunning = true;
        startTime = Time.time;
        elapsed = 0f;
        Debug.Log("[RaceTimer] Start line touched. Timer started.");
        OnStart?.Invoke();
    }

    public void StopTimer()
    {
        if (!IsRunning) return;
        IsRunning = false;
        HasFinished = true;
        elapsed = Time.time - startTime;
        Debug.Log($"[RaceTimer] Goal line fully cleared. Elapsed = {elapsed:F3} s");
        OnStop?.Invoke();
    }

    public void Invalidate(string reason)
    {
        if (Invalidated) return;
        Invalidated = true;
        InvalidReason = reason;
        Debug.LogWarning($"[RaceTimer] Run invalidated: {reason}");
        if (IsRunning)
        {
            IsRunning = false;
            OnStop?.Invoke();
        }
    }
}
