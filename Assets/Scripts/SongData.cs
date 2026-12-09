using UnityEngine;

// One song for the singing door: its clues, the answers the door accepts and its melody.
// Create more with Assets > Create > Singing Escape Room > Song.
[CreateAssetMenu(fileName = "NewSong", menuName = "Singing Escape Room/Song")]
public sealed class SongData : ScriptableObject
{
    public string title = "New song";

    [Tooltip("A guess is right if it contains any of these. Case, spaces and punctuation are ignored.")]
    public string[] acceptedAnswers = new string[0];
    [Tooltip("Wrong answers that deserve a nudge, such as songs with the same tune.")]
    public string[] nearMissAnswers = new string[0];
    [TextArea] public string nearMissReply = "Close, but not quite.";

    [Tooltip("One clue per brass object: star, star chart, music box.")]
    [TextArea(2, 4)] public string[] clues = new string[3];
    [Tooltip("Extra hints bought with the H key, from vague to nearly the answer. Each one costs time.")]
    [TextArea(2, 4)] public string[] extraHints = new string[0];
    [Tooltip("How many opening notes the music box plays.")]
    public int teaserNotes = 4;

    [Tooltip("Each note in semitones above the key note, from 0 to 12 (one octave).")]
    public int[] notes = new int[0];
    [Tooltip("Length of each note in beats. Missing entries count as 1 beat.")]
    public float[] beats = new float[0];
    public float beatSeconds = .4f;
    [Tooltip("Notes shown on one line of sheet music.")]
    public int phraseLength = 7;
    [Tooltip("Notes sung for the Silver Star. The Golden Star needs the whole song.")]
    public int shortVersionNotes = 7;

    public int NoteCount => notes == null ? 0 : notes.Length;
    public float Beats(int index) => beats != null && index < beats.Length && beats[index] > 0 ? beats[index] : 1;
    public float Seconds(int index) => Beats(index) * beatSeconds;
    public string Clue(int index) => clues != null && index < clues.Length ? clues[index] : "";

    public bool IsCorrectGuess(string guess) => MatchesAny(guess, acceptedAnswers);
    public bool IsNearMiss(string guess) => MatchesAny(guess, nearMissAnswers);

    static bool MatchesAny(string guess, string[] answers)
    {
        string text = Letters(guess);
        if (text.Length == 0 || answers == null) return false;
        foreach (string answer in answers) {
            string key = Letters(answer);
            if (key.Length > 0 && text.Contains(key)) return true;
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
        return "";
    }

    public const string ResourcePath = "Songs/TwinkleTwinkle";

    // Loads the room's song, falling back to the built-in copy if the asset is missing or broken.
    public static SongData Load()
    {
        var song = Resources.Load<SongData>(ResourcePath);
        if (song != null && song.Problem().Length == 0) return song;
        if (song != null) Debug.LogWarning("Song '" + song.title + "' " + song.Problem() + ". Using the built-in song.");
        return Twinkle();
    }

    public static SongData Twinkle()
    {
        var s = CreateInstance<SongData>();
        s.name = s.title = "Twinkle, Twinkle, Little Star";
        s.acceptedAnswers = new[] { "Twinkle Twinkle", "Twinkle Little Star", "Ah vous dirai-je maman" };
        s.nearMissAnswers = new[] { "Alphabet", "ABC", "Baa Baa" };
        s.nearMissReply = "Same tune, wrong words. The clues point at the night sky.";
        s.clues = new[] {
            "A brass star, warm from the lamp. Engraved on the back, half worn away: \"...how I wonder what you are.\"",
            "An astronomer's sketch: a diamond hung up above the world so high. In the margin one word is written twice, the second time smaller, like an echo.",
            "The music box clicks, plays four notes and jams. Scratched under the lid: \"Mozart wrote twelve variations on me.\"" };
        s.extraHints = new[] {
            "It's a lullaby, the kind sung to small children at bedtime.",
            "The tune is the same as the Alphabet Song. The words are about something you see at night.",
            "The first line goes: \"_______, _______, little star.\"" };
        s.teaserNotes = 4;
        s.notes = new[] {
            0,0,7,7,9,9,7, 5,5,4,4,2,2,0,
            7,7,5,5,4,4,2, 7,7,5,5,4,4,2,
            0,0,7,7,9,9,7, 5,5,4,4,2,2,0 };
        s.beats = new float[s.notes.Length];
        for (int i = 0; i < s.beats.Length; i++) s.beats[i] = i % 7 == 6 ? 2 : 1;
        s.beatSeconds = .4f; s.phraseLength = 7; s.shortVersionNotes = 7;
        return s;
    }
}
