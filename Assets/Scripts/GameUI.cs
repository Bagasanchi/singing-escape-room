using System;
using UnityEngine;
using UnityEngine.UIElements;

// The game's screen UI, built with UI Toolkit from Resources/UI/GameUI.uxml and GameUI.uss.
// MusicRoom decides what to show; this class only finds the elements and fills them in.
public sealed class GameUI
{
    readonly VisualElement hud, entry, end, pause, title, roomList, meterFill;
    readonly Label roomName, goal, clueCount, timer, difficultyChip, keys, bigClock, fps, crosshair, message, prompt,
        entryTitle, entryNote, endTitle, endStars, endDetail, micNote;
    readonly TextField entryField;
    readonly Button endNext, titleStart, titleDifficulty, titleMic;
    readonly Slider titleVolume, pauseVolume;
    float frameTime = 1 / 60f;

    public event Action EntrySubmitted, EntryCancelled, NextRoom, Retry, ToTitle, Resume, Restart, StartGame, CycleDifficulty, CycleMic;
    public event Action<int> RoomPicked;
    public event Action<float> VolumeChanged;

    public string EntryText => entryField.value;

    public static GameUI Create(GameObject host)
    {
        var settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/GameTheme");
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1280, 720);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = .5f;
        // Build the document while inactive so it attaches once, with everything set.
        var holder = new GameObject("Game UI");
        holder.SetActive(false);
        holder.transform.SetParent(host.transform, false);
        var document = holder.AddComponent<UIDocument>();
        document.panelSettings = settings;
        document.visualTreeAsset = Resources.Load<VisualTreeAsset>("UI/GameUI");
        holder.SetActive(true);
        return new GameUI(document.rootVisualElement);
    }

    GameUI(VisualElement root)
    {
        root.style.flexGrow = 1;
        hud = root.Q("hud"); entry = root.Q("entry"); end = root.Q("end"); pause = root.Q("pause"); title = root.Q("title");
        roomList = root.Q("roomList"); meterFill = root.Q("titleMeterFill");
        roomName = root.Q<Label>("roomName"); goal = root.Q<Label>("goal"); clueCount = root.Q<Label>("clueCount");
        timer = root.Q<Label>("timer"); difficultyChip = root.Q<Label>("difficultyChip"); keys = root.Q<Label>("keys");
        bigClock = root.Q<Label>("bigClock"); fps = root.Q<Label>("fps"); crosshair = root.Q<Label>("crosshair");
        message = root.Q<Label>("message"); prompt = root.Q<Label>("prompt");
        entryTitle = root.Q<Label>("entryTitle"); entryNote = root.Q<Label>("entryNote"); entryField = root.Q<TextField>("entryField");
        endTitle = root.Q<Label>("endTitle"); endStars = root.Q<Label>("endStars"); endDetail = root.Q<Label>("endDetail");
        micNote = root.Q<Label>("titleMicNote");
        endNext = root.Q<Button>("endNext"); titleStart = root.Q<Button>("titleStart");
        titleDifficulty = root.Q<Button>("titleDifficulty"); titleMic = root.Q<Button>("titleMic");
        titleVolume = root.Q<Slider>("titleVolume"); pauseVolume = root.Q<Slider>("pauseVolume");

        root.Q<Button>("entryConfirm").clicked += () => EntrySubmitted?.Invoke();
        root.Q<Button>("entryCancel").clicked += () => EntryCancelled?.Invoke();
        // Enter and Esc work while typing; trickle down so the text box doesn't swallow them first.
        entryField.RegisterCallback<KeyDownEvent>(e => {
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.StopPropagation(); EntrySubmitted?.Invoke(); }
            else if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); EntryCancelled?.Invoke(); }
        }, TrickleDown.TrickleDown);
        endNext.clicked += () => NextRoom?.Invoke();
        root.Q<Button>("endRetry").clicked += () => Retry?.Invoke();
        root.Q<Button>("endTitleScreen").clicked += () => ToTitle?.Invoke();
        root.Q<Button>("pauseResume").clicked += () => Resume?.Invoke();
        root.Q<Button>("pauseRestart").clicked += () => Restart?.Invoke();
        root.Q<Button>("pauseTitle").clicked += () => ToTitle?.Invoke();
        titleStart.clicked += () => StartGame?.Invoke();
        titleDifficulty.clicked += () => CycleDifficulty?.Invoke();
        titleMic.clicked += () => CycleMic?.Invoke();
        titleVolume.RegisterValueChangedCallback(e => VolumeChanged?.Invoke(e.newValue));
        pauseVolume.RegisterValueChangedCallback(e => VolumeChanged?.Invoke(e.newValue));
    }

    static void Show(VisualElement element, bool visible) => element.EnableInClassList("hidden", !visible);

    // ---- Exploring ----
    public void Status(string room, int found, int total, string goalText, string time, bool hintsOn, Difficulty difficulty)
    {
        Show(hud, true);
        roomName.text = room.ToUpperInvariant(); goal.text = goalText;
        clueCount.text = found + "/" + total + " clues"; timer.text = "Time " + time; difficultyChip.text = difficulty.ToString();
        keys.text = "WASD walk   •   Mouse look   •   E use" + (hintsOn ? "   •   H hint (-" + RunClock.HintCost + "s)" : "") + "   •   Esc pause";
    }
    public void HideHud() { Show(hud, false); Show(crosshair, false); Show(bigClock, false); Show(prompt, false); Show(message, false); }
    public void Countdown(string time, bool visible, bool urgent)
    {
        Show(bigClock, visible);
        bigClock.text = time;
        // Blink in the last 30 seconds.
        bigClock.EnableInClassList("urgent", urgent && Mathf.PingPong(Time.unscaledTime * 2, 1) > .5f);
    }
    public void Crosshair(bool visible) => Show(crosshair, visible);
    public void Prompt(string text) { Show(prompt, !string.IsNullOrEmpty(text)); prompt.text = text; }
    public void Message(string text) { Show(message, !string.IsNullOrEmpty(text)); message.text = text; }
    public void FrameRate(bool visible)
    {
        Show(fps, visible);
        if (!visible) return;
        frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, .05f);
        fps.text = Mathf.RoundToInt(1 / frameTime) + " fps   " + (frameTime * 1000).ToString("0.0") + " ms";
    }

    // ---- Text entry: the door plate or a number lock ----
    public bool EntryOpen => !entry.ClassListContains("hidden");
    public void OpenEntry(string heading, int maxLength)
    {
        Show(entry, true);
        entryTitle.text = heading; entryNote.text = "";
        entryField.maxLength = maxLength; entryField.SetValueWithoutNotify("");
        // Focus a moment later, so the E that opened the panel isn't typed into it.
        entryField.schedule.Execute(() => entryField.Focus()).ExecuteLater(80);
    }
    public void EntryNote(string text) => entryNote.text = text;
    public void ClearEntry() { entryField.SetValueWithoutNotify(""); entryField.Focus(); }
    public void CloseEntry() { Show(entry, false); entryField.Blur(); }

    // ---- End of a run ----
    public void Cleared(string room, bool golden, string details, bool hasNext)
    {
        Show(end, true);
        endTitle.text = room.ToUpperInvariant() + " CLEARED";
        endStars.text = golden ? "Golden Star  •  full song" : "Silver Star  •  opening phrase";
        endDetail.text = details;
        Show(endNext, hasNext);
    }
    public void OutOfTime(string details)
    {
        Show(end, true);
        endTitle.text = "OUT OF TIME";
        endStars.text = "No star this time";
        endDetail.text = details;
        Show(endNext, false);
    }

    // ---- Pause ----
    public void Paused(bool paused, float volume)
    {
        Show(pause, paused);
        if (paused) pauseVolume.SetValueWithoutNotify(volume);
    }

    // ---- Title screen ----
    public void Title(bool visible) => Show(title, visible);
    public void TitleRooms(string[] labels, bool[] open, int selected)
    {
        roomList.Clear();
        for (int i = 0; i < labels.Length; i++) {
            int index = i;
            var button = new Button(() => RoomPicked?.Invoke(index)) { text = labels[i] };
            button.AddToClassList("game-button");
            button.AddToClassList("room-button");
            if (i != selected) button.AddToClassList("quiet");
            else button.AddToClassList("selected");
            button.SetEnabled(open[i]);
            roomList.Add(button);
        }
    }
    public void TitleSettings(Difficulty difficulty, string mic, float volume, string startLabel)
    {
        titleDifficulty.text = difficulty + ":  " + (difficulty == Difficulty.Easy ? "wide pitch window, 60% of notes"
            : difficulty == Difficulty.Hard ? "tight pitch window, 80% of notes" : "1 semitone window, 70% of notes");
        titleMic.text = mic;
        titleVolume.SetValueWithoutNotify(volume);
        titleStart.text = startLabel;
    }
    public void MicCheck(float level, string note)
    {
        meterFill.style.width = Length.Percent(Mathf.Clamp01(level) * 100);
        micNote.text = note;
    }
}
