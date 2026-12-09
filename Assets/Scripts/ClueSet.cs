using UnityEngine;

// The brass clue objects: which one you're looking at, which you've read, and their glow.
public sealed class ClueSet
{
    public const int MusicBox = 2;
    readonly GameObject[] clues;
    readonly Renderer[][] brassParts;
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
        brassParts = new Renderer[clues.Length][];
        for (int i = 0; i < clues.Length; i++)
            brassParts[i] = System.Array.FindAll(clues[i].GetComponentsInChildren<Renderer>(), r => r.name == RoomProps.BrassPart);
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
            foreach (var part in brassParts[i]) part.material.color = RoomProps.Brass * glow;
        }
    }
}
