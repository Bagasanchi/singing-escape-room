using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs one attempt at the music room: explore, read clues, name the song, sing it, escape.
// It owns the run state; the room, clues, clock, microphone, guess panel and sounds live in their own classes.
// FirstPersonPlayer adds this component to the player when the scene starts.
[RequireComponent(typeof(FirstPersonPlayer))]
public sealed class MusicRoom : MonoBehaviour
{
    const float DoorReach = 2.5f, ClueReach = 2.6f, ExitZ = 3.35f, OpenDoorHeight = 3.55f;

    RoomCatalog.Room room;
    int roomIndex;
    SongData tune;
    Difficulty difficulty;
    ClueSet clues;
    GameObject door;
    readonly RunClock clock = new RunClock();
    readonly MicListener mic = new MicListener();
    readonly GuessPanel plate = new GuessPanel();
    readonly MelodyStaff staff = new MelodyStaff();
    RoomAudio sound;
    AudioSource speaker;
    Camera eye;
    FirstPersonPlayer walker;
    SingingLock song;
    float performanceStart, messageUntil;
    string message = "", prompt = "";
    int hintsUsed, wrongGuesses;
    bool full, open, encore, escaped, lost, preview, guessed, showFrameRate, unlocked, codeEntry, newBest;

    void Start()
    {
        roomIndex = Mathf.Clamp(GameSession.Room, 0, RoomCatalog.Rooms.Length - 1);
        room = RoomCatalog.Rooms[roomIndex];
        tune = SongData.Load(room.SongPath);
        unlocked = !tune.HasLock;
        difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("difficulty", (int)Difficulty.Normal), 0, 2);
        walker = GetComponent<FirstPersonPlayer>(); eye = walker.playerCamera.GetComponent<Camera>();
        speaker = gameObject.AddComponent<AudioSource>();
        sound = gameObject.AddComponent<RoomAudio>();
        var layout = RoomBuilder.Build(room.Theme);
        door = layout.Door;
        clues = new ClueSet(layout.Clues);
    }

    void Say(string text) { message = text; messageUntil = Time.unscaledTime + 7; }

    void Update()
    {
        var keys = Keyboard.current; if (keys == null) return;
        if (keys.f1Key.wasPressedThisFrame) showFrameRate = !showFrameRate;
        if (escaped || lost) {
            if (keys.rKey.wasPressedThisFrame) Reload();
            else if (escaped && keys.nKey.wasPressedThisFrame && roomIndex + 1 < RoomCatalog.Rooms.Length) { GameSession.Room = roomIndex + 1; Reload(); }
            return;
        }
        clues.Shine(Time.time);
        // The clock runs while you explore, stops while you sing, and stops for good once the door opens.
        if (!open && song == null) {
            if (clock.Run(Time.deltaTime)) sound.Tick();
            if (clock.OutOfTime) { Lose(); return; }
        }
        if (open && OpenDoorAndCheckExit()) return;
        prompt = "";
        // Stand still while singing or typing, so the performance has your full attention.
        walker.enabled = song == null && !plate.IsOpen;
        if (preview || plate.IsOpen) return;
        if (song != null) { UpdatePerformance(keys); return; }
        if (!open && keys.hKey.wasPressedThisFrame) GiveHint();
        LookForClues(keys);
        UpdateDoor(keys);
    }

    bool OpenDoorAndCheckExit()
    {
        var pos = door.transform.position; pos.y = Mathf.MoveTowards(pos.y, OpenDoorHeight, Time.deltaTime * 2); door.transform.position = pos;
        if (transform.position.z <= ExitZ) return false;
        StopListening(); speaker.Stop(); escaped = true; ReleaseCursor(); sound.Win();
        newBest = RoomRecords.Record(roomIndex, encore ? 2 : 1, clock.TimeLeft);
        return true;
    }

    void LookForClues(Keyboard keys)
    {
        clues.Looked = -1;
        if (!Physics.Raycast(eye.transform.position, eye.transform.forward, out var hit, ClueReach)) return;
        int index = clues.IndexOf(hit.transform);
        clues.Looked = index;
        if (index < 0) return;
        bool locked = !unlocked && index == tune.lockedClue;
        prompt = locked ? "E   Try the lock" : "E   Read clue";
        if (!keys.eKey.wasPressedThisFrame) return;
        if (locked) {
            Say(tune.lockedText);
            codeEntry = true; plate.Open("A brass lock with three number dials.\n\nType the code:", tune.lockCode.Length); ReleaseCursor();
            return;
        }
        clues.MarkFound(index);
        sound.Clue();
        Say(tune.Clue(index));
        if (index == tune.teaserClue && tune.teaserNotes > 0) StartCoroutine(Preview(Mathf.Min(tune.teaserNotes, tune.NoteCount)));
    }

    void UpdateDoor(Keyboard keys)
    {
        var door2D = new Vector2(RoomBuilder.DoorPosition.x, RoomBuilder.DoorPosition.z);
        bool atDoor = !encore && Vector2.Distance(new Vector2(transform.position.x, transform.position.z), door2D) < DoorReach;
        if (!atDoor) return;
        if (!guessed) {
            prompt = "E   Name the song";
            if (keys.eKey.wasPressedThisFrame) {
                codeEntry = false; plate.Open("The door has no handle, only a brass plate:\n\nNAME THE SONG, THEN SING IT", 40);
                if (wrongGuesses > 0) plate.Note = "Wrong guesses: " + wrongGuesses;
                ReleaseCursor();
            }
            return;
        }
        if (open) full = true;
        prompt = "E   Sing     P   Hear melody" + (open ? "" : "     Tab   Change length")
            + "\nM   Mic: " + MicListener.Label + "     Q   Difficulty: " + difficulty;
        if (!open && keys.tabKey.wasPressedThisFrame) full = !full;
        if (keys.mKey.wasPressedThisFrame) MicListener.ChooseNext();
        if (keys.qKey.wasPressedThisFrame) { difficulty = (Difficulty)(((int)difficulty + 1) % 3); PlayerPrefs.SetInt("difficulty", (int)difficulty); }
        if (keys.pKey.wasPressedThisFrame) StartCoroutine(Preview(full ? tune.NoteCount : tune.shortVersionNotes));
        else if (keys.eKey.wasPressedThisFrame) BeginPerformance();
    }

    void GiveHint()
    {
        var hints = tune.extraHints;
        if (hints == null || hints.Length == 0) { Say("No more hints in this room."); return; }
        if (hintsUsed < hints.Length) { clock.Spend(RunClock.HintCost); hintsUsed++; sound.Click(); }
        Say("Hint " + hintsUsed + "/" + hints.Length + ":  " + hints[Mathf.Max(0, hintsUsed - 1)]);
    }

    void SubmitCode()
    {
        if (plate.Text.Length == 0) return;
        if (tune.IsCode(plate.Text)) {
            unlocked = true; plate.Close(); LockCursor(); sound.Door();
            Say("Click. The lock springs open. Press E to look inside.");
            return;
        }
        sound.Wrong(); plate.Note = "The dials won't turn. Not that code."; plate.Clear();
    }

    void SubmitGuess()
    {
        if (SongData.Letters(plate.Text).Length == 0) return;
        if (tune.IsCorrectGuess(plate.Text)) {
            guessed = true; plate.Close(); LockCursor(); sound.Right();
            Say("The brass plate glows. The door is listening now: press E to sing it.");
            return;
        }
        wrongGuesses++; clock.Spend(RunClock.WrongGuessCost); sound.Wrong();
        plate.Note = "Wrong guesses: " + wrongGuesses;
        Say(tune.IsNearMiss(plate.Text)
            ? tune.nearMissReply
            : "The plate stays dark. " + (clues.AllFound ? "Read the clues again, or press H for a hint." : "Maybe another clue would help."));
        plate.Clear();
    }

    IEnumerator Preview(int count)
    {
        preview = true;
        var clip = RoomAudio.Melody(tune, count);
        speaker.clip = clip; speaker.Play();
        while (speaker.isPlaying) { if (Keyboard.current.escapeKey.wasPressedThisFrame) speaker.Stop(); yield return null; }
        speaker.clip = null; Destroy(clip);
        preview = false;
    }

    void BeginPerformance()
    {
        string error = mic.Start(Time.unscaledTime);
        if (error != null) { StopListening(); Say(error); return; }
        sound.Duck(true); staff.Reset();
        song = new SingingLock(tune, full, difficulty); performanceStart = Time.unscaledTime;
    }

    void UpdatePerformance(Keyboard keys)
    {
        if (keys.escapeKey.wasPressedThisFrame) { StopListening(); return; }
        float now = Time.unscaledTime;
        song.Advance(now - performanceStart);
        if (song.Count == song.Target) { FinishPerformance(); return; }
        var reading = mic.Read(now, out float hz, out string error);
        if (reading == MicListener.Reading.Failed) { StopListening(); Say(error); }
        else if (reading == MicListener.Reading.Heard) song.Hear(hz, now - performanceStart);
    }

    void FinishPerformance()
    {
        string score = song.Hits + " / " + song.Target + " notes";
        bool passed = song.Hits >= song.Required;
        int needed = song.Required;
        StopListening();
        if (!passed) { sound.Wrong(); Say(score + ". Match " + needed + " to pass. Press E at the door to retry."); return; }
        if (!open) sound.Door(); else sound.Right();
        open = true; encore = full;
        Say(score + (encore ? "   Golden Star earned!" : "   Door unlocked!") + " Walk through the doorway.");
    }

    void Lose()
    {
        lost = true; StopListening(); speaker.Stop(); StopAllCoroutines(); preview = false;
        plate.Close(); ReleaseCursor();
        sound.Lose();
    }

    static void Reload() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void ReleaseCursor() { walker.enabled = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void LockCursor() { walker.enabled = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    void StopListening() { mic.Stop(); song = null; if (sound) sound.Duck(false); }
    void OnDisable() { StopListening(); }

    void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 480f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float w = Screen.width / scale, h = Screen.height / scale;
        if (showFrameRate && Event.current.type == EventType.Repaint) RoomHud.FrameRate(w);
        if (escaped) { RoomHud.Cleared(w, h, room.Name, encore, clock.Text, hintsUsed, wrongGuesses, difficulty, newBest, roomIndex + 1 < RoomCatalog.Rooms.Length); return; }
        if (lost) { RoomHud.OutOfTime(w, h, guessed, clues.Found, clues.Count); return; }
        string goal = open ? "Exit through the singing door"
            : guessed ? "Sing at the door   •   " + (full ? "Full verse" : "Opening phrase")
            : clues.AllFound ? "Name the song at the door" : "Find the three glowing brass clues";
        RoomHud.Status(room.Name, clues.Found, clues.Count, goal, clock.Text, !open, difficulty);
        if (!open && clock.TimeLeft <= RunClock.WarningSeconds) RoomHud.Countdown(w, clock.Text, clock.TimeLeft <= RunClock.TickSeconds);
        bool showMessage = Time.unscaledTime < messageUntil;
        if (plate.IsOpen) {
            var result = plate.Draw(w, h);
            if (result == GuessPanel.Result.Submit) { if (codeEntry) SubmitCode(); else SubmitGuess(); }
            else if (result == GuessPanel.Result.Cancel) { plate.Close(); LockCursor(); }
            if (showMessage) RoomHud.Message(w, h, message);
            return;
        }
        RoomHud.Crosshair(w, h);
        if (song != null) { staff.Draw(w, h, song, mic.Level); return; }
        RoomHud.Prompt(w, h, preview ? "Listen to the melody    •    Esc   Stop" : prompt);
        if (showMessage) RoomHud.Message(w, h, message);
    }
}
