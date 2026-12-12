using System;
using UnityEngine;
using UnityEngine.UIElements;

// The game's screen UI, built with UI Toolkit from Resources/UI/GameUI.uxml and GameUI.uss.
// MusicRoom decides what to show; this class only finds the elements and fills them in.
public sealed class GameUI
{
    readonly VisualElement hud, entry, end, pause, title, roomList, meterFill, cluePips, journal, intro;
    readonly ScrollView journalList;
    readonly Label roomName, goal, clueCount, timer, difficultyChip, keys, bigClock, fps, crosshair, message, prompt,
        entryTitle, entryNote, endTitle, endStars, endDetail, micNote, roomNumber, introNumber, introName, introTagline, endFinale, titleProgress;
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
        cluePips = root.Q("cluePips"); journal = root.Q("journal"); intro = root.Q("intro"); journalList = root.Q<ScrollView>("journalList");
        roomNumber = root.Q<Label>("roomNumber"); introNumber = root.Q<Label>("introNumber"); introName = root.Q<Label>("introName");
        introTagline = root.Q<Label>("introTagline"); endFinale = root.Q<Label>("endFinale"); titleProgress = root.Q<Label>("titleProgress");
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
    public void Status(string room, int number, int rooms, bool[] found, string goalText, string time, bool hintsOn, Difficulty difficulty)
    {
        Show(hud, true);
        roomNumber.text = "ROOM " + number + "/" + rooms;
        roomName.text = room.ToUpperInvariant(); goal.text = goalText;
        int count = 0;
        // One dot per clue, lit once it has been read.
        while (cluePips.childCount < found.Length) { var pip = new VisualElement { pickingMode = PickingMode.Ignore }; pip.AddToClassList("pip"); cluePips.Add(pip); }
        for (int i = 0; i < found.Length; i++) { cluePips[i].EnableInClassList("lit", found[i]); if (found[i]) count++; }
        clueCount.text = count + "/" + found.Length + " clues"; timer.text = "Time " + time; difficultyChip.text = difficulty.ToString();
        keys.text = "WASD walk   •   E use   •   J journal" + (hintsOn ? "   •   H hint (-" + RunClock.HintCost + "s)" : "") + "   •   Esc pause";
    }
    public void HideHud() { Show(hud, false); Show(crosshair, false); Show(bigClock, false); Show(prompt, false); Show(message, false); Show(journal, false); Show(intro, false); }

    // Big room name in the middle of the screen when a run starts; it fades out by itself.
    public void Intro(int number, int rooms, string name, string tagline)
    {
        introNumber.text = "ROOM " + number + " OF " + rooms;
        introName.text = name.ToUpperInvariant();
        introTagline.text = tagline ?? "";
        intro.RemoveFromClassList("fading");
        Show(intro, true);
        intro.schedule.Execute(() => intro.AddToClassList("fading")).ExecuteLater(2600);
        intro.schedule.Execute(() => Show(intro, false)).ExecuteLater(3600);
    }

    // ---- Clue journal: everything read so far, so nothing is lost when a message fades ----
    public bool JournalOpen => !journal.ClassListContains("hidden");
    public void Journal(bool visible) => Show(journal, visible);
    public void JournalEntries(string[] entries, bool[] muted)
    {
        journalList.Clear();
        for (int i = 0; i < entries.Length; i++) {
            var label = new Label(entries[i]) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("journal-entry");
            if (muted[i]) label.AddToClassList("muted");
            journalList.Add(label);
        }
    }
    public void CountdownText(string time) => bigClock.text = time;
    public void Countdown(bool visible, bool urgent)
    {
        Show(bigClock, visible);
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
    public void Cleared(string room, bool golden, string details, bool hasNext, string finale = null)
    {
        Show(end, true);
        Show(endFinale, !string.IsNullOrEmpty(finale)); endFinale.text = finale ?? "";
        endTitle.text = room.ToUpperInvariant() + " CLEARED";
        endStars.text = golden ? "Golden Star  •  full song" : "Silver Star  •  opening phrase";
        endDetail.text = details;
        Show(endNext, hasNext);
    }
    public void OutOfTime(string details)
    {
        Show(end, true); Show(endFinale, false);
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
    public struct RoomCard
    {
        public string Name, Tagline, Record;
        public int Stars;
        public bool Open;
    }

    public void TitleRooms(RoomCard[] cards, int selected, string progress)
    {
        titleProgress.text = progress;
        roomList.Clear();
        for (int i = 0; i < cards.Length; i++) {
            int index = i;
            var card = cards[i];
            var button = new Button(() => RoomPicked?.Invoke(index)) { text = "" };
            button.AddToClassList("room-card");
            button.EnableInClassList("selected", i == selected);
            button.SetEnabled(card.Open);
            button.Add(Text((i + 1).ToString(), "room-card-number"));
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("room-card-text");
            text.Add(Text(card.Open ? card.Name : "Locked room", "room-card-name"));
            text.Add(Text(card.Open ? card.Tagline : "Clear room " + i + " to open it.", "room-card-line"));
            if (card.Open) text.Add(Text(card.Record, "room-card-line"));
            button.Add(text);
            // Two star slots: one lit silver for a clear, both gold for the full song.
            var stars = new VisualElement { pickingMode = PickingMode.Ignore };
            stars.AddToClassList("room-card-stars");
            for (int s = 0; s < 2; s++) {
                var star = new VisualElement { pickingMode = PickingMode.Ignore };
                star.AddToClassList("star");
                if (card.Stars == 2) star.AddToClassList("gold");
                else if (card.Stars == 1 && s == 0) star.AddToClassList("silver");
                stars.Add(star);
            }
            button.Add(stars);
            roomList.Add(button);
        }
        // Keep the chosen room in view when the list scrolls.
        if (selected >= 0 && selected < roomList.childCount) {
            var chosen = roomList[selected];
            roomList.schedule.Execute(() => title.Q<ScrollView>("roomScroll").ScrollTo(chosen)).ExecuteLater(50);
        }
    }

    static Label Text(string text, string className)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        return label;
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
