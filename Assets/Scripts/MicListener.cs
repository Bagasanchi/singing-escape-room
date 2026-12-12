using UnityEngine;

// Records from the chosen microphone and reports pitch and loudness every 20 ms.
public sealed class MicListener
{
    const int SampleRate = 22050;
    const string SavedMic = "microphone";
    AudioClip clip;
    string device;
    float[] raw, mono;
    float nextSample, lastHeard;
    int lastPosition;
    public float Level { get; private set; }
    public bool Listening => clip != null;

    public static bool HasMicrophone => Microphone.devices.Length > 0;
    public static string Chosen
    {
        get {
            string saved = PlayerPrefs.GetString(SavedMic, "");
            return System.Array.IndexOf(Microphone.devices, saved) >= 0 ? saved : Microphone.devices[0];
        }
    }
    public static void ChooseNext()
    {
        var all = Microphone.devices; if (all.Length == 0) return;
        int i = (System.Array.IndexOf(all, Chosen) + 1) % all.Length;
        PlayerPrefs.SetString(SavedMic, all[i]);
        label = null;
    }
    // Asking Windows for the microphone list is slow, so the label is worked out once and kept
    // until the player picks another microphone or starts recording.
    static string label;
    public static string Label
    {
        get {
            if (label != null) return label;
            if (!HasMicrophone) return label = "none found";
            string name = Chosen;
            return label = (name.Length > 26 ? name.Substring(0, 25) + "…" : name) + (Microphone.devices.Length > 1 ? "" : " (only one)");
        }
    }

    // Returns an error to show the player, or null once recording has started.
    public string Start(float now)
    {
        label = null;
        try {
            if (!HasMicrophone) return "No microphone found. Connect one and press E again.";
            device = Chosen; clip = Microphone.Start(device, true, 2, SampleRate);
            if (!clip) return "Microphone unavailable. Check microphone access and retry.";
            mono = new float[Mathf.NextPowerOfTwo(clip.frequency / 32)]; raw = new float[mono.Length * clip.channels];
            Level = 0; lastPosition = -1; lastHeard = now; nextSample = 0;
            return null;
        } catch (System.Exception) { Stop(); return "Microphone unavailable. Check input permissions and retry."; }
    }

    public enum Reading { Waiting, Heard, Failed }

    // Reads the newest audio. On Heard, hz holds the pitch (0 when unvoiced); on Failed, error says why.
    public Reading Read(float now, out float hz, out string error)
    {
        hz = 0; error = null;
        if (now < nextSample) return Reading.Waiting;
        nextSample = now + .02f;
        int pos = Microphone.GetPosition(device);
        if (pos <= 0 || pos == lastPosition) {
            if (now - lastHeard > 3) { error = "No microphone signal. Check the input device and retry."; return Reading.Failed; }
            return Reading.Waiting;
        }
        if (lastPosition < 0 && pos < mono.Length) return Reading.Waiting;
        lastPosition = pos; lastHeard = now;
        if (!clip.GetData(raw, (pos - mono.Length + clip.samples) % clip.samples)) { error = "Could not read microphone. Try again."; return Reading.Failed; }
        double sum = 0;
        for (int i = 0; i < mono.Length; i++) { mono[i] = raw[i * clip.channels]; sum += mono[i] * mono[i]; }
        // Loudness on a decibel scale: -60 dB reads empty, 0 dB full. It falls back slowly so the meter is readable.
        float db = 10 * Mathf.Log10((float)(sum / mono.Length) + 1e-10f);
        Level = Mathf.Max(Mathf.Clamp01((db + 60) / 60), Level * .85f);
        hz = SingingLock.Detect(mono, clip.frequency);
        return Reading.Heard;
    }

    public void Stop()
    {
        if (clip) { Microphone.End(device); Object.Destroy(clip); }
        clip = null;
    }
}
