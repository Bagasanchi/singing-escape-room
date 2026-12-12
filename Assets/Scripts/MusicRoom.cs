using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs one attempt at a room: title screen, explore, read clues, open the lock, name the song, sing it, escape.
// It owns the run state; the room, clues, clock, microphone, UI and sounds live in their own classes.
// FirstPersonPlayer adds this component to the player when the scene starts.
[RequireComponent(typeof(FirstPersonPlayer))]
public sealed class MusicRoom : MonoBehaviour
{
    const float DoorReach = 2.5f, ClueReach = 2.6f, ExitZ = 3.35f, OpenDoorHeight = 3.55f;
    enum Phase { Title, Exploring, Paused, Cleared, OutOfTime }

    RoomCatalog.Room room;
    int roomIndex;
    SongData tune;
    Difficulty difficulty;
    ClueSet clues;
    GameObject door;
    readonly RunClock clock = new RunClock();
    readonly MicListener mic = new MicListener();
    readonly MelodyStaff staff = new MelodyStaff();
    GameUI ui;
    RoomAudio sound;
    AudioSource speaker;
    Camera eye;
    FirstPersonPlayer walker;
    SingingLock song;
    Phase phase;
    float performanceStart, messageUntil, micCheckRestart;
    string message = "";
    int hintsUsed, wrongGuesses, entryClosedFrame = -10;
    bool full, open, encore, preview, guessed, showFrameRate, unlocked, codeEntry, lockSeen;

    void Start()
    {
        // A baked room scene knows which room it is, so pressing Play in one of them starts that room.
        var baked = FindAnyObjectByType<BakedRoom>();
        if (baked) GameSession.Room = baked.roomIndex;
        roomIndex = Mathf.Clamp(GameSession.Room, 0, RoomCatalog.Rooms.Length - 1);
        room = RoomCatalog.Rooms[roomIndex];
        tune = SongData.Load(room.SongPath);
        unlocked = !tune.HasLock;
        difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("difficulty", (int)Difficulty.Normal), 0, 2);
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 1);
        Time.timeScale = 1;
        // Only plain GUI calls are used in OnGUI, so skip Unity's extra layout pass (it ran the drawing twice a frame).
        useGUILayout = false;
        walker = GetComponent<FirstPersonPlayer>(); eye = walker.playerCamera.GetComponent<Camera>();
        speaker = gameObject.AddComponent<AudioSource>();
        sound = gameObject.AddComponent<RoomAudio>();
        var layout = baked ? baked.Layout : RoomBuilder.Build(room);
        door = layout.Door;
        clues = new ClueSet(layout.Clues);
        ui = GameUI.Create(gameObject);
        WireUI();
        if (GameSession.ShowTitle) ShowTitle(); else BeginRun();
    }

    void WireUI()
    {
        ui.EntrySubmitted += () => { if (codeEntry) SubmitCode(); else SubmitGuess(); };
        ui.EntryCancelled += () => { ui.CloseEntry(); LockCursor(); entryClosedFrame = Time.frameCount; };
        ui.NextRoom += () => { if (roomIndex + 1 < RoomCatalog.Rooms.Length) { GameSession.Room = roomIndex + 1; Reload(); } };
        ui.Retry += Reload;
        ui.Restart += Reload;
        ui.ToTitle += () => { GameSession.ShowTitle = true; Reload(); };
        ui.Resume += () => SetPaused(false);
        ui.StartGame += () => { if (RoomRecords.Unlocked(roomIndex)) BeginRun(); };
        ui.RoomPicked += index => { if (index != roomIndex) { GameSession.Room = index; Reload(); } };
        ui.CycleDifficulty += () => { CycleDifficulty(); RefreshTitle(); };
        ui.CycleMic += () => { MicListener.ChooseNext(); mic.Stop(); StartMicCheck(); RefreshTitle(); };
        ui.VolumeChanged += v => { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); };
    }

    // ---- Title screen ----
    void ShowTitle()
    {
        phase = Phase.Title;
        ReleaseCursor();
        ui.HideHud();
        ui.Title(true);
        RefreshTitle();
        StartMicCheck();
    }

    void RefreshTitle()
    {
        var rooms = RoomCatalog.Rooms;
        var cards = new GameUI.RoomCard[rooms.Length];
        for (int i = 0; i < rooms.Length; i++) {
            int stars = RoomRecords.Stars(i);
            cards[i] = new GameUI.RoomCard {
                Name = rooms[i].Name, Tagline = rooms[i].Tagline, Stars = stars, Open = RoomRecords.Unlocked(i),
                Record = stars == 0 ? "Not cleared yet"
                    : (stars == 2 ? "Golden Star" : "Silver Star") + "   •   best " + RunClock.Format(RoomRecords.BestTimeLeft(i)) + " left" };
        }
        ui.TitleRooms(cards, roomIndex, "Rooms cleared " + RoomRecords.ClearedCount() + " / " + rooms.Length
            + "      •      Stars " + RoomRecords.TotalStars() + " / " + rooms.Length * 2);
        ui.TitleSettings(difficulty, "Mic: " + MicListener.Label, AudioListener.volume,
            "Enter " + room.Name + "\n(Enter)");
    }

    void StartMicCheck()
    {
        string error = mic.Start(Time.unscaledTime);
        ui.MicCheck(0, error ?? "Say something: the bar should move. If it doesn't, pick another microphone.");
        if (error != null) micCheckRestart = Time.unscaledTime + 2;
    }

    void UpdateMicCheck()
    {
        float now = Time.unscaledTime;
        if (!mic.Listening) { if (now > micCheckRestart && MicListener.HasMicrophone) StartMicCheck(); return; }
        var reading = mic.Read(now, out _, out string error);
        if (reading == MicListener.Reading.Failed) {
            mic.Stop(); micCheckRestart = now + 2;
            ui.MicCheck(0, error);
            return;
        }
        ui.MicCheck(mic.Level, mic.Level > .25f ? "The microphone hears you." : "Say something: the bar should move. If it doesn't, pick another microphone.");
    }

    void BeginRun()
    {
        GameSession.ShowTitle = false;
        mic.Stop();
        ui.Title(false);
        phase = Phase.Exploring;
        LockCursor();
        ui.Intro(roomIndex + 1, RoomCatalog.Rooms.Length, room.Name, room.Tagline);
        Say("Find the glowing brass clues, work out the song, then sing it at the door. J opens your clue journal.");
        RefreshJournal();
    }

    void CycleDifficulty()
    {
        difficulty = (Difficulty)(((int)difficulty + 1) % 3);
        PlayerPrefs.SetInt("difficulty", (int)difficulty);
    }

    void Say(string text) { message = text; messageUntil = Time.unscaledTime + 7; }

    // ---- Every frame ----
    void Update()
    {
        var keys = Keyboard.current; if (keys == null) return;
        if (keys.f1Key.wasPressedThisFrame) showFrameRate = !showFrameRate;
        ui.FrameRate(showFrameRate);
        switch (phase) {
            case Phase.Title:
                UpdateMicCheck();
                if (keys.enterKey.wasPressedThisFrame && RoomRecords.Unlocked(roomIndex)) BeginRun();
                return;
            case Phase.Paused:
                if (keys.escapeKey.wasPressedThisFrame) SetPaused(false);
                return;
            case Phase.Cleared:
            case Phase.OutOfTime:
                if (keys.rKey.wasPressedThisFrame) Reload();
                else if (keys.tKey.wasPressedThisFrame) { GameSession.ShowTitle = true; Reload(); }
                else if (phase == Phase.Cleared && keys.nKey.wasPressedThisFrame && roomIndex + 1 < RoomCatalog.Rooms.Length) { GameSession.Room = roomIndex + 1; Reload(); }
                return;
        }
        UpdateExploring(keys);
        RefreshHud();
    }

    void UpdateExploring(Keyboard keys)
    {
        clues.Shine(Time.time);
        // The clock runs while you explore, stops while you sing, and stops for good once the door opens.
        if (!open && song == null) {
            if (clock.Run(Time.deltaTime)) sound.Tick();
            if (clock.OutOfTime) { Lose(); return; }
        }
        if (open && OpenDoorAndCheckExit()) return;
        prompt = "";
        // Stand still while singing or typing, so the performance has your full attention.
        walker.enabled = song == null && !ui.EntryOpen;
        if (ui.EntryOpen) return;
        if (preview) { if (keys.escapeKey.wasPressedThisFrame) speaker.Stop(); prompt = "Listen to the melody   •   Esc  stop"; return; }
        if (song != null) { UpdatePerformance(keys); return; }
        // The Esc that closed a panel must not also open the pause menu.
        if (keys.escapeKey.wasPressedThisFrame && Time.frameCount > entryClosedFrame + 1) { SetPaused(true); return; }
        if (keys.jKey.wasPressedThisFrame) { RefreshJournal(); ui.Journal(!ui.JournalOpen); sound.Click(); }
        if (!open && keys.hKey.wasPressedThisFrame) GiveHint();
        LookForClues(keys);
        UpdateDoor(keys);
    }

    string prompt = "";

    // The HUD text only changes when a second ticks by or the goal changes, so it is rebuilt only then:
    // building these strings every frame made garbage that the game had to stop and clean up now and then.
    int hudKey = -1;

    void RefreshHud()
    {
        if (phase != Phase.Exploring) return;
        int key = Mathf.CeilToInt(clock.TimeLeft) * 256 + clues.Found * 32 + (open ? 16 : 0) + (guessed ? 8 : 0) + (full ? 4 : 0) + (int)difficulty;
        if (key != hudKey) {
            hudKey = key;
            string goal = open ? "Walk out through the singing door"
                : guessed ? "Sing at the door   •   " + (full ? "Full song" : "Opening phrase")
                : clues.AllFound ? "Name the song at the door" : "Find the three glowing brass clues";
            string time = clock.Text;
            ui.Status(room.Name, roomIndex + 1, RoomCatalog.Rooms.Length, clues.Flags, goal, time, !open, difficulty);
            ui.CountdownText(time);
        }
        ui.Countdown(!open && clock.TimeLeft <= RunClock.WarningSeconds, clock.TimeLeft <= RunClock.TickSeconds);
        bool singing = song != null;
        ui.Crosshair(!singing && !ui.EntryOpen);
        ui.Prompt(singing || ui.EntryOpen ? "" : prompt);
        ui.Message(!singing && Time.unscaledTime < messageUntil ? message : "");
    }

    bool OpenDoorAndCheckExit()
    {
        var pos = door.transform.position; pos.y = Mathf.MoveTowards(pos.y, OpenDoorHeight, Time.deltaTime * 2); door.transform.position = pos;
        if (transform.position.z <= ExitZ) return false;
        StopListening(); speaker.Stop(); sound.Win();
        bool newBest = RoomRecords.Record(roomIndex, encore ? 2 : 1, clock.TimeLeft);
        phase = Phase.Cleared; ReleaseCursor(); ui.HideHud();
        int total = RoomCatalog.Rooms.Length;
        string finale = RoomRecords.ClearedCount() == total
            ? "Every room is open! All " + total + " escaped   •   Stars " + RoomRecords.TotalStars() + " / " + total * 2
              + (RoomRecords.TotalStars() < total * 2 ? "\nGo back for Golden Stars by singing the full songs." : "\nA perfect run. Bravo!")
            : null;
        ui.Cleared(room.Name, encore,
            "Time left " + clock.Text + "   •   Hints " + hintsUsed + "   •   Wrong guesses " + wrongGuesses + "   •   " + difficulty
            + (newBest ? "\nNew best for this room!" : ""),
            roomIndex + 1 < total, finale);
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
            if (!lockSeen) { lockSeen = true; RefreshJournal(); }
            codeEntry = true; ui.OpenEntry("A brass lock with three number dials. Type the code:", tune.lockCode.Length); ReleaseCursor();
            return;
        }
        clues.MarkFound(index);
        RefreshJournal();
        sound.Clue();
        Say(tune.Clue(index));
        if (index == tune.teaserClue && tune.teaserNotes > 0) StartCoroutine(Preview(Mathf.Min(tune.teaserNotes, tune.NoteCount)));
    }

    string doorPrompt, doorPromptMic;
    int doorPromptKey = -1;

    void UpdateDoor(Keyboard keys)
    {
        var door2D = new Vector2(RoomBuilder.DoorPosition.x, RoomBuilder.DoorPosition.z);
        bool atDoor = !encore && Vector2.Distance(new Vector2(transform.position.x, transform.position.z), door2D) < DoorReach;
        if (!atDoor) return;
        if (!guessed) {
            prompt = "E   Name the song";
            if (keys.eKey.wasPressedThisFrame) {
                codeEntry = false; ui.OpenEntry("The door has no handle, only a brass plate:  NAME THE SONG, THEN SING IT", 40);
                if (wrongGuesses > 0) ui.EntryNote("Wrong guesses: " + wrongGuesses);
                ReleaseCursor();
            }
            return;
        }
        if (open) full = true;
        // Rebuilt only when one of its parts changes (it used to be rebuilt, and the mic list re-read, every frame).
        int key = (open ? 1 : 0) + (full ? 2 : 0) + (int)difficulty * 4;
        if (key != doorPromptKey || doorPromptMic != MicListener.Label) {
            doorPromptKey = key; doorPromptMic = MicListener.Label;
            doorPrompt = "E   Sing     P   Hear melody" + (open ? "" : "     Tab   " + (full ? "Full song" : "Opening phrase"))
                + "\nM   Mic: " + doorPromptMic + "     Q   Difficulty: " + difficulty;
        }
        prompt = doorPrompt;
        if (!open && keys.tabKey.wasPressedThisFrame) full = !full;
        if (keys.mKey.wasPressedThisFrame) MicListener.ChooseNext();
        if (keys.qKey.wasPressedThisFrame) CycleDifficulty();
        if (keys.pKey.wasPressedThisFrame) StartCoroutine(Preview(full ? tune.NoteCount : tune.shortVersionNotes));
        else if (keys.eKey.wasPressedThisFrame) BeginPerformance();
    }

    void GiveHint()
    {
        var hints = tune.extraHints;
        if (hints == null || hints.Length == 0) { Say("No more hints in this room."); return; }
        if (hintsUsed < hints.Length) { clock.Spend(RunClock.HintCost); hintsUsed++; sound.Click(); }
        Say("Hint " + hintsUsed + "/" + hints.Length + ":  " + hints[Mathf.Max(0, hintsUsed - 1)]);
        RefreshJournal();
    }

    void SubmitCode()
    {
        if (ui.EntryText.Length == 0) return;
        if (tune.IsCode(ui.EntryText)) {
            unlocked = true; ui.CloseEntry(); LockCursor(); sound.Door(); RefreshJournal();
            Say("Click. The lock springs open. Press E to look inside.");
            return;
        }
        sound.Wrong(); ui.EntryNote("The dials won't turn. Not that code."); ui.ClearEntry();
    }

    void SubmitGuess()
    {
        string guess = ui.EntryText;
        if (SongData.Letters(guess).Length == 0) return;
        if (tune.IsCorrectGuess(guess)) {
            guessed = true; ui.CloseEntry(); LockCursor(); sound.Right(); RefreshJournal();
            Say("The brass plate glows. The door is listening now: press E to sing it.");
            return;
        }
        wrongGuesses++; clock.Spend(RunClock.WrongGuessCost); sound.Wrong(); RefreshJournal();
        ui.EntryNote("Wrong guesses: " + wrongGuesses + "   (-" + RunClock.WrongGuessCost + "s)");
        Say(tune.IsNearMiss(guess)
            ? tune.nearMissReply
            : "The plate stays dark. " + (clues.AllFound ? "Read the clues again, or press H for a hint." : "Maybe another clue would help."));
        ui.ClearEntry();
    }

    // The journal lists each clue (read or not), the lock, hints bought and the song once named.
    void RefreshJournal()
    {
        var entries = new System.Collections.Generic.List<string>(); var muted = new System.Collections.Generic.List<bool>();
        string[] spots = { "On the table", "On the wall", "On the side table" };
        for (int i = 0; i < clues.Count; i++) {
            bool lockedHere = tune.HasLock && i == tune.lockedClue && !unlocked;
            string where = i < spots.Length ? spots[i] : "Clue " + (i + 1);
            if (clues.IsFound(i)) { entries.Add(where + ":  " + tune.Clue(i)); muted.Add(false); }
            else if (lockedHere && lockSeen) { entries.Add(where + " (locked):  " + tune.lockedText); muted.Add(false); }
            else { entries.Add(where + ":  not read yet." + (lockedHere ? " It looks locked." : "")); muted.Add(true); }
        }
        var hints = tune.extraHints;
        for (int i = 0; hints != null && i < hintsUsed && i < hints.Length; i++) { entries.Add("Hint " + (i + 1) + ":  " + hints[i]); muted.Add(false); }
        if (guessed) { entries.Add("The song:  " + tune.title + ". Sing it at the door."); muted.Add(false); }
        else if (wrongGuesses > 0) { entries.Add("Wrong guesses so far: " + wrongGuesses); muted.Add(true); }
        ui.JournalEntries(entries.ToArray(), muted.ToArray());
    }

    IEnumerator Preview(int count)
    {
        preview = true;
        var clip = RoomAudio.Melody(tune, count);
        speaker.clip = clip; speaker.Play();
        while (speaker.isPlaying) yield return null;
        speaker.clip = null; Destroy(clip);
        preview = false;
    }

    // ---- Singing ----
    void BeginPerformance()
    {
        string error = mic.Start(Time.unscaledTime);
        if (error != null) { StopListening(); Say(error); return; }
        sound.Duck(true); staff.Reset(); ui.Journal(false);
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
        if (!passed) { sound.Wrong(); Say(score + ". Match " + needed + " to pass. Press E at the door to try again."); return; }
        if (!open) sound.Door(); else sound.Right();
        open = true; encore = full;
        Say(score + (encore ? "   Golden Star earned!" : "   Door unlocked!") + "  Walk through the doorway"
            + (encore ? "." : ", or sing the full song first for a Golden Star."));
    }

    // ---- Run endings, pause and helpers ----
    void Lose()
    {
        StopListening(); speaker.Stop(); StopAllCoroutines(); preview = false;
        ui.CloseEntry(); phase = Phase.OutOfTime; ReleaseCursor(); ui.HideHud();
        sound.Lose();
        ui.OutOfTime("The candles gutter and the door stays shut.\n"
            + (guessed ? "You knew the song. Sing it a little sooner next time."
               : clues.Found < clues.Count ? "Clues read: " + clues.Found + "/" + clues.Count
               : "The clues were all there. H buys a hint when you're stuck."));
    }

    void SetPaused(bool paused)
    {
        phase = paused ? Phase.Paused : Phase.Exploring;
        Time.timeScale = paused ? 0 : 1;
        AudioListener.pause = paused;
        ui.Paused(paused, AudioListener.volume);
        if (paused) ReleaseCursor(); else LockCursor();
    }

    static void Reload()
    {
        Time.timeScale = 1; AudioListener.pause = false;
        RoomScenes.Load(GameSession.Room);
    }
    void ReleaseCursor() { walker.enabled = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void LockCursor() { walker.enabled = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    void StopListening() { mic.Stop(); song = null; if (sound) sound.Duck(false); }
    void OnDisable() { StopListening(); }

    // The sheet music is still drawn with IMGUI: it's a custom drawing, not a form.
    void OnGUI()
    {
        if (song == null) return;
        float scale = Mathf.Min(Screen.width / 800f, Screen.height / 480f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        staff.Draw(Screen.width / scale, Screen.height / scale, song, mic.Level);
    }
}
