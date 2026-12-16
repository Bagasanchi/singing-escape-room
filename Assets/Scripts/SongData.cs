using UnityEngine;

// One song for the singing door: its clues, the answers the door accepts and its melody.
// Create more with Assets > Create > Singing Escape Room > Song.
[CreateAssetMenu(fileName = "NewSong", menuName = "Singing Escape Room/Song")]
public sealed class SongData : ScriptableObject
{
    public string title = "New song";

    [Tooltip("A guess is right if it contains any of these (an answer of one or two letters must be the whole guess). Case, spaces and punctuation are ignored.")]
    public string[] acceptedAnswers = new string[0];
    [Tooltip("Wrong answers that deserve a nudge, such as songs with the same tune.")]
    public string[] nearMissAnswers = new string[0];
    [TextArea] public string nearMissReply = "Close, but not quite.";

    [Tooltip("One clue per brass object: star, star chart, music box.")]
    [TextArea(2, 4)] public string[] clues = new string[3];
    [Tooltip("Extra hints bought with the H key, from vague to nearly the answer. Each one costs time.")]
    [TextArea(2, 4)] public string[] extraHints = new string[0];
    [Tooltip("Which clue plays the opening notes when read (0, 1 or 2), and how many notes it plays.")]
    public int teaserClue = 2;
    public int teaserNotes = 4;

    [Tooltip("A clue that stays locked until the player types the code. -1 means no lock.")]
    public int lockedClue = -1;
    public string lockCode = "";
    [Tooltip("What the player reads on the locked clue before opening it.")]
    [TextArea(2, 4)] public string lockedText = "";

    [Tooltip("Each note in semitones above the key note, from 0 to 12 (one octave).")]
    public int[] notes = new int[0];
    [Tooltip("Length of each note in beats. Missing entries count as 1 beat.")]
    public float[] beats = new float[0];
    public float beatSeconds = .4f;
    [Tooltip("Notes shown on one line of sheet music, when Phrase Starts is empty.")]
    public int phraseLength = 7;
    [Tooltip("Optional: the note where each line of sheet music begins, such as 0, 5, 10. Overrides Phrase Length.")]
    public int[] phraseStarts = new int[0];
    [Tooltip("Notes sung for the Silver Star. The Golden Star needs the whole song.")]
    public int shortVersionNotes = 7;

    public int NoteCount => notes == null ? 0 : notes.Length;
    public float Beats(int index) => beats != null && index < beats.Length && beats[index] > 0 ? beats[index] : 1;
    public float Seconds(int index) => Beats(index) * beatSeconds;
    public string Clue(int index) => clues != null && index < clues.Length ? clues[index] : "";
    public bool HasLock => lockedClue >= 0 && !string.IsNullOrEmpty(lockCode);
    public bool IsCode(string typed) => HasLock && (typed ?? "").Replace(" ", "") == lockCode;

    // Sheet music lines: phrase p covers notes PhraseStart(p) up to PhraseStart(p+1).
    public int PhraseCount(int target)
    {
        int count = 0;
        while (PhraseStart(count) < target) count++;
        return count;
    }
    public int PhraseStart(int phrase)
    {
        if (phraseStarts != null && phraseStarts.Length > 0)
            return phrase < phraseStarts.Length ? phraseStarts[phrase] : int.MaxValue;
        return phrase * Mathf.Max(1, phraseLength);
    }
    public int PhraseOf(int note)
    {
        int p = 0;
        while (PhraseStart(p + 1) <= note) p++;
        return p;
    }

    public bool IsCorrectGuess(string guess) => MatchesAny(guess, acceptedAnswers);
    public bool IsNearMiss(string guess) => MatchesAny(guess, nearMissAnswers);

    static bool MatchesAny(string guess, string[] answers)
    {
        string text = Letters(guess);
        if (text.Length == 0 || answers == null) return false;
        foreach (string answer in answers) {
            string key = Letters(answer);
            // A very short answer such as "f u" must be the whole guess, or words like "beautiful" would match it.
            if (key.Length > 0 && (key.Length <= 2 ? text == key : text.Contains(key))) return true;
        }
        return false;
    }
    public static string Letters(string text)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in (text ?? "").ToLowerInvariant()) if (char.IsLetter(c)) sb.Append(c);
        return sb.ToString();
    }

    // Problems that would break the room or the sheet music. Empty means the song is usable.
    public string Problem()
    {
        if (NoteCount == 0) return "has no notes";
        foreach (int n in notes) if (n < 0 || n > 12) return "has a note outside 0 to 12";
        if (phraseLength < 1) return "needs a phrase length of at least 1";
        if (shortVersionNotes < 1 || shortVersionNotes > NoteCount) return "has a short version longer than the song";
        if (acceptedAnswers == null || acceptedAnswers.Length == 0) return "has no accepted answers";
        if (beatSeconds <= 0) return "needs a beat length above 0";
        if (phraseStarts != null && phraseStarts.Length > 0) {
            if (phraseStarts[0] != 0) return "needs Phrase Starts to begin at 0";
            for (int i = 1; i < phraseStarts.Length; i++) if (phraseStarts[i] <= phraseStarts[i - 1]) return "needs Phrase Starts in increasing order";
        }
        if (HasLock && (lockedClue >= Clues || lockCode.Length == 0)) return "has a lock on a clue that doesn't exist";
        return "";
    }

    int Clues => clues == null ? 0 : clues.Length;

    // Loads a room's song from Resources, falling back to the built-in copy if the asset is missing or broken.
    public static SongData Load(string resourcePath)
    {
        var song = Resources.Load<SongData>(resourcePath);
        if (song != null && song.Problem().Length == 0) return song;
        if (song != null) Debug.LogWarning("Song '" + song.title + "' " + song.Problem() + ". Using the built-in song.");
        else if (resourcePath != TwinklePath && resourcePath != RowBoatPath) Debug.LogError("No song asset at Resources/" + resourcePath + ". Using Twinkle Twinkle instead.");
        return resourcePath == RowBoatPath ? RowYourBoat() : Twinkle();
    }
    public const string TwinklePath = "Songs/TwinkleTwinkle", RowBoatPath = "Songs/RowYourBoat";

    public static SongData Twinkle()
    {
        var s = CreateInstance<SongData>();
        s.name = s.title = "Twinkle, Twinkle, Little Star";
        s.acceptedAnswers = new[] { "Twinkle Twinkle", "Twinkle Little Star", "Ah vous dirai-je maman" };
        s.nearMissAnswers = new[] { "Alphabet", "ABC", "Baa Baa" };
        s.nearMissReply = "Same tune, wrong words. The clues point at the night sky.";
        s.clues = new[] {
            "A brass star, warm from the lamp. Engraved on the back, half worn away: \"...how I wonder what you are.\"",
            TwinkleChart,
            "The music box clicks, plays four notes and jams. Scratched under the lid: \"Mozart wrote twelve variations on me.\"" };
        s.extraHints = new[] {
            "It's a lullaby, the kind sung to small children at bedtime.",
            "The tune is the same as the Alphabet Song. The words are about something you see at night.",
            "The first line goes: \"_______, _______, little star.\"" };
        s.teaserClue = 2; s.teaserNotes = 4;
        s.lockedClue = 2; s.lockCode = "359"; s.lockedText = TwinkleLock;
        s.notes = new[] {
            0,0,7,7,9,9,7, 5,5,4,4,2,2,0,
            7,7,5,5,4,4,2, 7,7,5,5,4,4,2,
            0,0,7,7,9,9,7, 5,5,4,4,2,2,0 };
        s.beats = new float[s.notes.Length];
        for (int i = 0; i < s.beats.Length; i++) s.beats[i] = i % 7 == 6 ? 2 : 1;
        s.beatSeconds = .4f; s.phraseLength = 7; s.shortVersionNotes = 7;
        return s;
    }

    public const string TwinkleChart = "An astronomer's sketch: a diamond hung up above the world so high. One word in the margin is written twice, like an echo. "
        + "Three constellations are circled: Lyra with 5 stars, Cygnus with 9 and Aquila with 3. Tiny numbers beside them read Lyra 2, Cygnus 3, Aquila 1.";
    public const string TwinkleLock = "The music box is shut with a three-digit brass lock. Engraved on the lid: \"Count the stars, in order.\"";

    public static SongData RowYourBoat()
    {
        var s = CreateInstance<SongData>();
        s.name = s.title = "Row, Row, Row Your Boat";
        s.acceptedAnswers = new[] { "Row Row Row", "Row Your Boat" };
        s.nearMissAnswers = new[] { "Michael", "Ashore", "Sailor", "Sea" };
        s.nearMissReply = "Wrong boat song. This one drifts gently down a stream, and it's sung as a round.";
        s.clues = new[] {
            "A brass-trimmed oar lies across the table. Carved along the handle: \"...life is but a dream.\"",
            RowBoatMap,
            "You wind the little boat. It rocks on its stand and plays five slow notes. Stamped under the keel: \"Gently!\"" };
        s.extraHints = new[] {
            "It's a round: groups sing the same tune, each starting one line after the last.",
            "It's a children's song about a small boat drifting down a stream.",
            "The first line goes: \"___, ___, ___ your boat.\"" };
        s.teaserClue = 2; s.teaserNotes = 5;
        s.lockedClue = 2; s.lockCode = "874"; s.lockedText = RowBoatLock;
        // Row, row, row your boat / gently down the stream / merrily x4 / life is but a dream.
        s.notes = new[] { 0,0,0,2,4, 4,2,4,5,7, 12,12,12,7,7,7,4,4,4,0,0,0, 7,5,4,2,0 };
        s.beats = new float[] { 3,3,2,1,3, 2,1,2,1,6, 1,1,1,1,1,1,1,1,1,1,1,1, 2,1,2,1,6 };
        s.beatSeconds = .3f; s.phraseStarts = new[] { 0, 5, 10, 22 }; s.phraseLength = 5; s.shortVersionNotes = 10;
        return s;
    }

    public const string RowBoatMap = "A river map pinned to the wall. The same cheerful word is pencilled four times along the current. "
        + "Three locks are marked with their depths: Mill lock 7 ft, Bridge lock 4 ft, Ferry lock 8 ft. An arrow shows the stream runs from the Ferry, past the Mill, to the Bridge.";
    public const string RowBoatLock = "A little brass rowing boat sits in a locked cage with three number dials. A tag reads: \"Depths, in the order the water flows.\"";
}
