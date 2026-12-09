using UnityEngine;

// The music room's on-screen text: status box, prompts, messages and end screens.
public static class RoomHud
{
    static GUIStyle countdown;

    public static void Status(string roomName, int found, int total, string goal, string time, bool hintsOn, Difficulty difficulty)
    {
        GUI.Box(new Rect(14,14,330,82), roomName.ToUpperInvariant() + "    •    " + found + "/" + total + " clues\n" + goal
            + "\nTime  " + time + (hintsOn ? "      H   Hint (-" + RunClock.HintCost + "s)" : "")
            + "\nWASD   Walk      Mouse   Look      " + difficulty);
    }

    // A big clock in the last minute, flashing red in the last 30 seconds.
    public static void Countdown(float w, string time, bool urgent)
    {
        if (countdown == null) countdown = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        countdown.normal.textColor = Color.Lerp(new Color(1,.3f,.25f), Color.white, Mathf.PingPong(Time.time * 2, 1) * (urgent ? 1 : .3f));
        GUI.Label(new Rect(w/2-60,12,120,32), time, countdown);
    }

    // F1 shows the frame rate, smoothed so it's readable.
    static float frameTime = 1 / 60f;
    public static void FrameRate(float w)
    {
        frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, .05f);
        GUI.Label(new Rect(w-110,8,100,20), Mathf.RoundToInt(1 / frameTime) + " fps  " + (frameTime * 1000).ToString("0.0") + " ms");
    }

    public static void Crosshair(float w, float h) { GUI.Label(new Rect(w/2-3,h/2-10,18,20), "+"); }
    public static void Prompt(float w, float h, string text) { if (text.Length > 0) GUI.Box(new Rect(w/2-255,h-72,510,52), text); }
    public static void Message(float w, float h, string text) { GUI.Box(new Rect(w/2-315,h-132,630,50), text); }

    public static void Cleared(float w, float h, string roomName, bool golden, string timeLeft, int hints, int wrongGuesses, Difficulty difficulty, bool newBest, bool hasNext)
    {
        GUI.Box(new Rect(w/2-200,h/2-90,400,180), roomName.ToUpperInvariant() + " CLEARED\n\n" + (golden ? "Golden Star  •  Full verse" : "Silver Star  •  Opening phrase")
            + "\n\nTime left  " + timeLeft + "     Hints  " + hints + "     Wrong guesses  " + wrongGuesses
            + "\nDifficulty  " + difficulty + (newBest ? "     •     New best!" : "")
            + "\n\n" + (hasNext ? "N   Next room      " : "") + "R   Play again");
    }

    public static void OutOfTime(float w, float h, bool guessed, int found, int total)
    {
        GUI.Box(new Rect(w/2-200,h/2-70,400,140), "OUT OF TIME\n\nThe candles gutter and the door stays shut.\n"
            + (guessed ? "You knew the song. Sing it a little sooner next time." : found < total ? "Clues found  " + found + "/" + total : "The clues were all there.")
            + "\n\nR   Try again");
    }
}
