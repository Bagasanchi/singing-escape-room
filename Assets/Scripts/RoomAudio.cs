using UnityEngine;

// All of the room's sounds, synthesised at startup so the game needs no audio files.
public sealed class RoomAudio : MonoBehaviour
{
    const int Rate = 22050;
    AudioSource effects, ambience;
    AudioClip clue, wrong, right, door, win, lose, tick, click;

    void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false; effects.spatialBlend = 0;
        ambience = gameObject.AddComponent<AudioSource>();
        ambience.loop = true; ambience.volume = .35f; ambience.spatialBlend = 0;
        ambience.clip = RoomTone(6); ambience.Play();
        clue = Tones("Clue", .09f, .7f, 880, 1320);
        wrong = Buzz();
        right = Tones("Right", .14f, .6f, 523.25f, 659.25f, 783.99f);
        win = Tones("Win", .16f, .6f, 523.25f, 659.25f, 783.99f, 1046.5f, 1046.5f);
        lose = Tones("Lose", .28f, .55f, 392, 349.23f, 311.13f, 261.63f);
        door = Rumble();
        tick = Tones("Tick", .03f, .5f, 1800);
        click = Tones("Click", .02f, .4f, 1200);
    }

    public void Clue() { effects.pitch = Random.Range(.92f, 1.08f); effects.PlayOneShot(clue); effects.pitch = 1; }
    public void Wrong() => effects.PlayOneShot(wrong, .8f);
    public void Right() => effects.PlayOneShot(right);
    public void Door() => effects.PlayOneShot(door);
    public void Win() { ambience.Stop(); effects.PlayOneShot(win); }
    public void Lose() { ambience.Stop(); effects.PlayOneShot(lose); }
    public void Tick() => effects.PlayOneShot(tick, .5f);
    public void Click() => effects.PlayOneShot(click, .6f);
    // Quieter room tone while the microphone listens, so the game doesn't hear itself.
    public void Duck(bool down) => ambience.volume = down ? .05f : .35f;

    // The song's opening notes as plain sine tones in C, for the music box and the "hear melody" key.
    public static AudioClip Melody(SongData song, int count)
    {
        int total = 0;
        for (int n = 0; n < count; n++) total += Mathf.RoundToInt(Rate * song.Seconds(n));
        var data = new float[total]; int start = 0;
        for (int n = 0; n < count; n++) {
            int length = Mathf.RoundToInt(Rate * song.Seconds(n));
            float hz = 261.63f * Mathf.Pow(2, song.notes[n] / 12f);
            for (int i = 0; i < length * .88f; i++)
                data[start + i] = .18f * Mathf.Sin(2 * Mathf.PI * hz * i / Rate) * Mathf.Min(1, i / 100f) * Mathf.Exp(-3f * i / length);
            start += length;
        }
        return Make("Melody", data);
    }

    // A run of short notes, each sliding from one frequency into the next.
    static AudioClip Tones(string name, float noteSeconds, float volume, params float[] hz)
    {
        int noteLength = Mathf.RoundToInt(noteSeconds * Rate), tailLength = noteLength * 2;
        var data = new float[noteLength * (hz.Length - (hz.Length == 2 ? 1 : 0)) + tailLength];
        if (hz.Length == 2) {
            // Two values mean one note gliding from the first pitch to the second.
            double phase = 0;
            for (int i = 0; i < noteLength + tailLength; i++) {
                float t = (float)i / noteLength, f = Mathf.Lerp(hz[0], hz[1], Mathf.Min(t, 1));
                phase += 2 * Mathf.PI * f / Rate;
                data[i] = volume * (float)System.Math.Sin(phase) * Mathf.Exp(-3 * t);
            }
        } else {
            for (int n = 0; n < hz.Length; n++) {
                int start = n * noteLength, length = n == hz.Length - 1 ? noteLength + tailLength : noteLength * 2;
                for (int i = 0; i < length && start + i < data.Length; i++) {
                    float t = (float)i / Rate, env = Mathf.Exp(-t / (noteSeconds * (n == hz.Length - 1 ? 2.5f : 1.2f)));
                    float wave = Mathf.Sin(2 * Mathf.PI * hz[n] * t) + .25f * Mathf.Sin(4 * Mathf.PI * hz[n] * t);
                    data[start + i] += volume * .8f * wave * env;
                }
            }
        }
        return Make(name, data);
    }
    static AudioClip Buzz()
    {
        var data = new float[Mathf.RoundToInt(.35f * Rate)];
        for (int i = 0; i < data.Length; i++) {
            float t = (float)i / Rate, f = Mathf.Lerp(180, 120, t / .35f);
            float square = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t));
            data[i] = .25f * square * (1 - t / .35f);
        }
        return Make("Wrong", data);
    }
    static AudioClip Rumble()
    {
        var data = new float[Rate * 2]; float low = 0; var noise = new System.Random(7);
        for (int i = 0; i < data.Length; i++) {
            float t = (float)i / Rate;
            low += ((float)noise.NextDouble() * 2 - 1 - low) * .02f;
            data[i] = (low * 3 + .3f * Mathf.Sin(2 * Mathf.PI * 55 * t)) * Mathf.Sin(Mathf.PI * t / 2) * .6f;
        }
        return Make("Door", data);
    }
    // Low brown noise with a slow swell: the sound of a quiet old room.
    static AudioClip RoomTone(float seconds)
    {
        int length = Mathf.RoundToInt(seconds * Rate); var data = new float[length];
        float brown = 0; var noise = new System.Random(3);
        for (int i = 0; i < length; i++) {
            brown = Mathf.Clamp(brown + ((float)noise.NextDouble() * 2 - 1) * .02f, -1, 1) * .998f;
            float t = (float)i / Rate;
            data[i] = brown * .25f + .03f * Mathf.Sin(2 * Mathf.PI * 65.4f * t) * (.6f + .4f * Mathf.Sin(2 * Mathf.PI * t / seconds));
        }
        // Crossfade the ends so the loop has no seam.
        int fade = Rate / 2;
        for (int i = 0; i < fade; i++) { float a = (float)i / fade; data[i] = data[i] * a + data[length - fade + i] * (1 - a); }
        System.Array.Resize(ref data, length - fade);
        return Make("Room tone", data);
    }
    static AudioClip Make(string name, float[] data)
    {
        // 5 ms fades on both ends stop clicks.
        int edge = Mathf.Min(Rate / 200, data.Length / 2);
        for (int i = 0; i < edge; i++) { float a = (float)i / edge; data[i] *= a; data[data.Length - 1 - i] *= a; }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
