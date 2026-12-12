using UnityEngine;

// The brass clue objects: which one you're looking at, which you've read, and their glow.
public sealed class ClueSet
{
    public const int MusicBox = 2;
    readonly GameObject[] clues;
    // Each clue's brass parts share one material, so its glow is one colour change per frame.
    readonly Material[] glow;
    readonly bool[] found;
    public int Count => clues.Length;
    public int Found { get; private set; }
    public bool AllFound => Found == clues.Length;
    public int Looked { get; set; } = -1;
    public bool IsFound(int index) => found[index];
    // Read-only view for the HUD's clue dots.
    public bool[] Flags => found;

    public ClueSet(GameObject[] clues)
    {
        this.clues = clues;
        found = new bool[clues.Length];
        glow = new Material[clues.Length];
        for (int i = 0; i < clues.Length; i++) {
            glow[i] = new Material(RoomProps.Paint(RoomProps.Brass)) { name = "Clue glow " + i };
            foreach (var r in clues[i].GetComponentsInChildren<Renderer>())
                if (r.name == RoomProps.BrassPart) r.sharedMaterial = glow[i];
        }
    }

    // Index of the clue a raycast hit, or -1.
    public int IndexOf(Transform hit)
    {
        for (int i = 0; i < clues.Length; i++) if (hit.IsChildOf(clues[i].transform)) return i;
        return -1;
    }

    public void MarkFound(int index)
    {
        if (found[index]) return;
        found[index] = true; Found++;
    }

    // Unread clues pulse softly, the one you look at brightens, and read ones dim.
    public void Shine(float time)
    {
        for (int i = 0; i < clues.Length; i++) {
            float glow = found[i] ? .8f : i == Looked ? 1.35f : 1 + .12f * Mathf.Sin(time * 3 + i);
            this.glow[i].color = RoomProps.Brass * glow;
        }
    }
}
