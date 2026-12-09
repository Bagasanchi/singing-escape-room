using System;
using UnityEngine;

public enum Difficulty { Easy, Normal, Hard }

// Each note has a fixed time slot. The first steady pitch sets the singer's key,
// and notes count in any octave, so a low or high voice is never marked wrong.
public sealed class SingingLock
{
    const float KeyLockSeconds = .06f, MatchSeconds = .08f;
    public readonly Difficulty Level;
    // Semitones of leeway, and share of notes needed to pass.
    public float Tolerance => Level == Difficulty.Easy ? 1.5f : Level == Difficulty.Hard ? .6f : 1f;
    public float PassShare => Level == Difficulty.Easy ? .6f : Level == Difficulty.Hard ? .8f : .7f;
    public readonly SongData Song;
    public float Beat => Song.beatSeconds;
    public float LeadIn => 4 * Beat;
    public int Count { get; private set; }
    public int Target { get; }
    public int Hits { get; private set; }
    public int Required => Mathf.CeilToInt(Target * PassShare);
    public readonly bool[] Matched;
    public float Progress { get; private set; }
    public string Guidance { get; private set; }
    float start, end, lastHeard = -1, credit, tonic, candidate, candidateTime;
    bool keyed, hasCandidate;
    public bool Keyed => keyed;
    public SingingLock(SongData song, bool full, Difficulty level = Difficulty.Normal) {
        Song = song; Level = level;
        Target = full ? song.NoteCount : song.shortVersionNotes;
        Matched = new bool[Target];
        start = LeadIn; end = start + Song.Seconds(0);
        Guidance = "Get ready";
    }
    public void Advance(float time) {
        while (Count < Target && time >= end) {
            Count++; start = end; end += Song.Seconds(Count);
            credit = 0; Guidance = "Sing the highlighted note";
        }
        Progress = Mathf.Clamp01((time-start)/(end-start));
        if (time < LeadIn) Guidance = "Get ready   " + Mathf.CeilToInt((LeadIn-time)/Beat);
    }
    public void Hear(float hz, float time) {
        Advance(time);
        float dt = Mathf.Clamp(time - Mathf.Max(lastHeard,start), 0, .04f);
        lastHeard = time;
        if (Count >= Target || time < start || Matched[Count]) return;
        if (hz <= 0) { Guidance = "Sing the highlighted note"; return; }
        float pitch = 12*Mathf.Log(hz/440f,2);
        if (!keyed) {
            // Wait for a steady pitch so a cough or a crackle can't set the key.
            float implied = pitch - Song.notes[Count];
            if (hasCandidate && Mathf.Abs(Fold(implied - candidate)) < .5f) candidateTime += dt;
            else { candidate = implied; candidateTime = dt; hasCandidate = true; }
            if (candidateTime < KeyLockSeconds) { Guidance = "Hold the note"; return; }
            tonic = candidate; keyed = true;
            credit = candidateTime - dt;
        }
        float error = Fold(pitch - tonic - Song.notes[Count]);
        if (Mathf.Abs(error) > Tolerance) { Guidance = error < 0 ? "Sing higher" : "Sing lower"; return; }
        credit += dt;
        Guidance = "On pitch";
        if (credit >= MatchSeconds) { Matched[Count] = true; Hits++; Guidance = "Matched"; }
    }

    // Wraps a pitch difference into -6..6 semitones, so octaves don't matter.
    static float Fold(float semitones) => semitones - 12 * Mathf.Round(semitones / 12);

    public static float Detect(float[] samples, int rate)
    {
        // Compare a waveform with delayed copies, choosing its first strong peak.
        int n = samples.Length / 2;
        double energy = 0;
        for (int i=0; i<n; i++) energy += samples[i]*samples[i];
        if (energy/n < .000018) return 0;
        double prev = 0, before = 0;
        int end = Math.Min(rate / 65, n-1);
        for (int lag=Math.Max(2,rate/1050); lag<=end; lag++)
        {
            double dot=0, other=0;
            for (int i=0; i<n; i++) { float b=samples[i+lag]; dot+=samples[i]*b; other+=b*b; }
            double score=dot/Math.Sqrt(energy*other+1e-15);
            if (prev > .86 && prev >= score && prev > before) return (float)rate/(lag-1);
            before=prev; prev=score;
        }
        return 0;
    }
}
