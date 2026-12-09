using UnityEngine;

// The brass plate on the door where the player types the song's name.
public sealed class GuessPanel
{
    public enum Result { None, Submit, Cancel }
    public bool IsOpen { get; private set; }
    public string Text { get; private set; } = "";
    int openedFrame;

    public void Open() { IsOpen = true; Text = ""; openedFrame = Time.frameCount; }
    public void Close() { IsOpen = false; }
    public void Clear() { Text = ""; }

    public Result Draw(float w, float h, int wrongGuesses)
    {
        var e = Event.current;
        if (e.type == EventType.KeyDown) {
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); return Result.Submit; }
            if (e.keyCode == KeyCode.Escape) { e.Use(); return Result.Cancel; }
        }
        GUI.Box(new Rect(w/2-220,h/2-80,440,150), "The door has no handle, only a brass plate:\n\nNAME THE SONG, THEN SING IT"
            + (wrongGuesses > 0 ? "\n\nWrong guesses: " + wrongGuesses : ""));
        // Skip the frame the panel opened so the E press doesn't land in the box.
        if (Time.frameCount > openedFrame) {
            GUI.SetNextControlName("Guess");
            Text = GUI.TextField(new Rect(w/2-180,h/2+12,360,26), Text, 40);
            GUI.FocusControl("Guess");
        }
        GUI.Label(new Rect(w/2-180,h/2+44,360,20), "Enter   Guess        Esc   Back");
        return Result.None;
    }
}
