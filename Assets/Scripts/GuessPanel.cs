using UnityEngine;

// A small text-entry panel: the brass plate on the door, or a clue's number lock.
public sealed class GuessPanel
{
    public enum Result { None, Submit, Cancel }
    public bool IsOpen { get; private set; }
    public string Text { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Note = "";
    int openedFrame, maxLength;

    public void Open(string title, int maxLength)
    {
        IsOpen = true; Text = ""; Note = ""; Title = title; this.maxLength = maxLength;
        openedFrame = Time.frameCount;
    }
    public void Close() { IsOpen = false; }
    public void Clear() { Text = ""; }

    public Result Draw(float w, float h)
    {
        var e = Event.current;
        if (e.type == EventType.KeyDown) {
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); return Result.Submit; }
            if (e.keyCode == KeyCode.Escape) { e.Use(); return Result.Cancel; }
        }
        GUI.Box(new Rect(w/2-220,h/2-80,440,150), Title + (Note.Length > 0 ? "\n\n" + Note : ""));
        // Skip the frame the panel opened so the E press doesn't land in the box.
        if (Time.frameCount > openedFrame) {
            GUI.SetNextControlName("Guess");
            Text = GUI.TextField(new Rect(w/2-180,h/2+12,360,26), Text, maxLength);
            GUI.FocusControl("Guess");
        }
        GUI.Label(new Rect(w/2-180,h/2+44,360,20), "Enter   Confirm        Esc   Back");
        return Result.None;
    }
}
