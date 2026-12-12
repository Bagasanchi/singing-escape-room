using System.Collections.Generic;
using UnityEngine;

// The look of each material: wood with grain, floorboards, plaster, fabric, stone, paper, polished metal,
// glowing flames. Textures are small (256-512 px), tile seamlessly and are measured in metres.
// They are saved under Resources/Surfaces by the bake tool; if they are missing they are generated here.
public enum Finish { Paint, Wood, Floor, Plaster, Fabric, Stone, Paper, Metal, Lacquer, Wax, Glass, Glow, Leather }

public static class Surfaces
{
    public static readonly string[] TextureNames = {
        "Wood", "WoodNormal", "Floor", "FloorNormal", "Plaster", "PlasterNormal",
        "Fabric", "FabricNormal", "Stone", "StoneNormal", "Paper" };

    static readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

    public static Texture2D Get(string name)
    {
        if (loaded.TryGetValue(name, out var t) && t) return t;
        t = Resources.Load<Texture2D>("Surfaces/" + name);
        if (!t) t = Make(name);
        loaded[name] = t;
        return t;
    }

    // Fills in a copy of the base Lit material for a colour and finish.
    public static void Apply(Material m, Color color, Finish finish)
    {
        m.color = color;
        float smooth = .3f, metal = 0, tile = 2;
        string albedo = null, normal = null; float bump = 1;
        switch (finish) {
            case Finish.Wood: albedo = "Wood"; normal = "WoodNormal"; smooth = .42f; bump = .35f; tile = 1.5f; break;
            case Finish.Floor: albedo = "Floor"; normal = "FloorNormal"; smooth = .25f; tile = .5f; bump = .7f; break;
            case Finish.Plaster: albedo = "Plaster"; normal = "PlasterNormal"; smooth = .1f; tile = .5f; bump = .7f; break;
            case Finish.Fabric: albedo = "Fabric"; normal = "FabricNormal"; smooth = .04f; tile = 4; bump = .8f; break;
            case Finish.Leather: albedo = "Fabric"; normal = "PlasterNormal"; smooth = .45f; tile = 3; bump = .5f; break;
            case Finish.Stone: albedo = "Stone"; normal = "StoneNormal"; smooth = .12f; tile = 1; break;
            case Finish.Paper: albedo = "Paper"; smooth = .08f; tile = 2; break;
            case Finish.Metal: smooth = .78f; metal = .95f; break;
            case Finish.Lacquer: smooth = .85f; break;
            case Finish.Wax: smooth = .5f; break;
            case Finish.Glass: smooth = .95f; metal = .1f; break;
            case Finish.Paint: smooth = .38f; break;
        }
        if (albedo != null) { m.SetTexture("_BaseMap", Get(albedo)); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
        if (normal != null) { m.SetTexture("_BumpMap", Get(normal)); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (finish == Finish.Glow) {
            m.SetFloat("_Smoothness", .2f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 4);
            // Flames add a little warm light to the baked lighting too.
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
    }

    // ---- Texture generation ----
    public static Texture2D Make(string name)
    {
        bool isNormal = name.EndsWith("Normal");
        int size = name.StartsWith("Floor") ? 512 : 256;
        var heights = new float[size * size];
        var colors = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float u = (float)x / size, v = (float)y / size;
                float h = Height(name.Replace("Normal", ""), u, v, out float shade);
                heights[y * size + x] = h;
                byte g = (byte)(Mathf.Clamp01(shade) * 255);
                colors[y * size + x] = new Color32(g, g, g, 255);
            }
        if (isNormal) {
            float strength = name.StartsWith("Floor") ? 6 : name.StartsWith("Fabric") ? 3 : 2.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) {
                    float dx = heights[y * size + (x + 1) % size] - heights[y * size + (x + size - 1) % size];
                    float dy = heights[((y + 1) % size) * size + x] - heights[((y + size - 1) % size) * size + x];
                    var n = new Vector3(-dx * strength, -dy * strength, 1).normalized;
                    colors[y * size + x] = new Color32((byte)((n.x * .5f + .5f) * 255), (byte)((n.y * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), 255);
                }
        }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, isNormal) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        tex.SetPixels32(colors); tex.Apply(true);
        return tex;
    }

    // Height (for bumps) and brightness (for colour) of each surface at (u, v), both roughly 0..1.
    static float Height(string kind, float u, float v, out float shade)
    {
        switch (kind) {
            case "Wood": {
                // Long, fine streaks along u with gently drifting growth lines: subtle, like sanded hardwood.
                float streaks = Fbm(u * 2, v * 32, 3, 2, 32);
                float drift = Fbm(u * 1, v * 4, 2, 1, 4) * .6f;
                float lines = Mathf.SmoothStep(.35f, .5f, Mathf.Abs(Mathf.Repeat(v * 16 + drift, 1) - .5f) * 2);
                shade = .84f + .1f * streaks - .07f * lines;
                return streaks * .7f - lines * .3f;
            }
            case "Floor": {
                // Planks 1/6 m wide along u, each with its own end joint, tint and grain. One tile is 2 m (tile = .5).
                const int planks = 12;
                float row = v * planks; int index = Mathf.FloorToInt(row); float across = row - index;
                float offset = Hash(index, 7) ;
                float along = Mathf.Repeat(u + offset, 1) * 2; float within = along - Mathf.Floor(along);
                float seam = Mathf.Min(Mathf.SmoothStep(0, .04f, across), Mathf.SmoothStep(0, .04f, 1 - across));
                float joint = Mathf.Min(Mathf.SmoothStep(0, .006f, within), Mathf.SmoothStep(0, .006f, 1 - within));
                float grain = Fbm(u * 4 + index * 3.1f, v * planks * 6, 3, 4, planks * 6);
                float tint = .86f + .14f * Hash(index, 3);
                float edges = Mathf.Min(seam, joint);
                shade = tint * (.9f + .1f * grain) * (.55f + .45f * edges);
                return edges * .85f + grain * .15f;
            }
            case "Plaster": {
                float n = Fbm(u * 6, v * 6, 5, 6, 6);
                float speck = Fbm(u * 48, v * 48, 2, 48, 48);
                shade = .88f + .1f * n + .04f * speck;
                return n * .7f + speck * .3f;
            }
            case "Fabric": {
                // A simple over-under weave.
                float wx = Mathf.Sin(u * Mathf.PI * 2 * 64), wy = Mathf.Sin(v * Mathf.PI * 2 * 64);
                float weave = (Mathf.Repeat(Mathf.Floor(u * 64) + Mathf.Floor(v * 64), 2) < 1 ? wx : wy) * .5f + .5f;
                float n = Fbm(u * 8, v * 8, 3, 8, 8);
                shade = .8f + .12f * weave + .1f * n;
                return weave * .7f + n * .3f;
            }
            case "Stone": {
                float n = Fbm(u * 4, v * 4, 5, 4, 4);
                float pits = Mathf.SmoothStep(.55f, .7f, Fbm(u * 16 + 3, v * 16, 3, 16, 16));
                shade = .7f + .3f * n - .15f * pits;
                return n - pits * .5f;
            }
            default: { // Paper
                float n = Fbm(u * 20, v * 3, 3, 20, 3);
                shade = .93f + .07f * n;
                return n;
            }
        }
    }

    // Seamless noise: gradient noise on a lattice that wraps every `px` by `py` cells.
    static float Fbm(float x, float y, int octaves, float px, float py)
    {
        float sum = 0, amp = .5f, norm = 0;
        for (int o = 0; o < octaves; o++) {
            sum += amp * Noise(x, y, Mathf.RoundToInt(px), Mathf.RoundToInt(py));
            norm += amp; amp *= .5f; x *= 2; y *= 2; px *= 2; py *= 2;
        }
        return sum / norm;
    }
    static float Noise(float x, float y, int px, int py)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float Dot(int ix, int iy, float dx, float dy)
        {
            float a = Hash(((ix % px) + px) % px, ((iy % py) + py) % py) * Mathf.PI * 2;
            return Mathf.Cos(a) * dx + Mathf.Sin(a) * dy;
        }
        float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
        float a0 = Mathf.Lerp(Dot(x0, y0, fx, fy), Dot(x0 + 1, y0, fx - 1, fy), sx);
        float a1 = Mathf.Lerp(Dot(x0, y0 + 1, fx, fy - 1), Dot(x0 + 1, y0 + 1, fx - 1, fy - 1), sx);
        return Mathf.Lerp(a0, a1, sy) * .7f + .5f;
    }
    static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return (h ^ (h >> 16)) / (float)uint.MaxValue;
    }
}
