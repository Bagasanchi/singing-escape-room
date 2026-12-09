using UnityEngine;

// The run's pressure: a countdown that hints and wrong guesses eat into.
public sealed class RunClock
{
    public const float TimeLimit = 300, HintCost = 30, WrongGuessCost = 15, WarningSeconds = 60, TickSeconds = 30;
    public float TimeLeft { get; private set; } = TimeLimit;
    public bool OutOfTime => TimeLeft <= 0;

    // Returns true when a new second starts inside the last TickSeconds, so the caller can tick.
    public bool Run(float deltaTime)
    {
        if (OutOfTime) return false;
        float before = TimeLeft;
        TimeLeft = Mathf.Max(0, TimeLeft - deltaTime);
        return TimeLeft <= TickSeconds && Mathf.Ceil(TimeLeft) < Mathf.Ceil(before);
    }

    // Penalties never end the run by themselves: at least one second is left to react.
    public void Spend(float seconds) { TimeLeft = Mathf.Max(Mathf.Min(1, TimeLeft), TimeLeft - seconds); }

    public string Text => Format(TimeLeft);
    public static string Format(float seconds) { int s = Mathf.CeilToInt(seconds); return s / 60 + ":" + (s % 60).ToString("00"); }
}
