using UnityEngine;

// Builds the room's props in code: the three brass clue objects and the decor around them.
// Every part is a light, hand-shaped mesh from PropMesh (rounded boxes, turned shapes) with a real finish
// from Surfaces (grained wood, polished brass, fabric, glowing flames).
public static partial class RoomProps
{
    public static readonly Color Brass = new Color(.93f,.65f,.22f);
    internal static readonly Color Wood = new Color(.36f,.20f,.09f), DarkWood = new Color(.22f,.12f,.06f),
        Paper = new Color(.93f,.88f,.76f), Ink = new Color(.16f,.14f,.13f), Rug = new Color(.45f,.12f,.14f),
        RugBorder = new Color(.78f,.58f,.30f), Silver = new Color(.75f,.78f,.85f), Wax = new Color(.96f,.92f,.82f),
        Flame = new Color(1,.75f,.3f), WarmGlass = new Color(1,.8f,.45f);
    static Material baseMaterial;
    // Brass parts carry this name so the room can make clue objects glow.
    public const string BrassPart = "Brass";

    // One material per colour and finish, shared by every part painted that way. Giving each part its own copy
    // made over a hundred materials per room for the graphics card to switch between.
    static readonly System.Collections.Generic.Dictionary<(Color, Finish), Material> palette = new System.Collections.Generic.Dictionary<(Color, Finish), Material>();
    static System.Collections.Generic.Dictionary<Color, Finish> finishes;

    public static void Init(Material material)
    {
        // In the editor (when baking) the materials become saved assets, so they must not be destroyed.
        if (Application.isPlaying) foreach (var old in palette.Values) if (old) Object.Destroy(old);
        palette.Clear();
        baseMaterial = material;
    }

    // The finish each named colour gets. Any other colour is painted (satin).
    public static Finish FinishOf(Color color)
    {
        if (finishes == null) {
            finishes = new System.Collections.Generic.Dictionary<Color, Finish>();
            foreach (var c in new[] { Wood, DarkWood, Plank }) finishes[c] = Finish.Wood;
            foreach (var c in new[] { Brass, Silver }) finishes[c] = Finish.Metal;
            foreach (var c in new[] { Paper, Cream, Cardboard }) finishes[c] = Finish.Paper;
            foreach (var c in new[] { Rug, RugBorder, Velvet, Rope, Hay }) finishes[c] = Finish.Fabric;
            finishes[Stone] = Finish.Stone; finishes[Black] = Finish.Lacquer; finishes[Wax] = Finish.Wax;
            finishes[Leather] = Finish.Leather; finishes[Chalk] = Finish.Stone; finishes[Water] = Finish.Glass;
            foreach (var c in new[] { Flame, WarmGlass, Ember }) finishes[c] = Finish.Glow;
        }
        return finishes.TryGetValue(color, out var f) ? f : Finish.Paint;
    }

    public static Material Paint(Color color) => Paint(color, FinishOf(color));
    public static Material Paint(Color color, Finish finish)
    {
        if (!palette.TryGetValue((color, finish), out var material) || !material) {
            material = new Material(baseMaterial) { name = finish + " " + ColorUtility.ToHtmlStringRGB(color) };
            Surfaces.Apply(material, color, finish);
            palette[(color, finish)] = material;
        }
        return material;
    }

    // One part of a prop. Sizes work like Unity's primitives (a cylinder of size.y is 2 x size.y tall),
    // so the room code reads the same, but the meshes are PropMesh's rounded, lighter ones.
    public static GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 size, Color color,
        Vector3 euler = default, bool solid = true)
    {
        Mesh mesh; Vector3 scale = Vector3.one;
        switch (shape) {
            case PrimitiveType.Cube: mesh = PropMesh.Box(size); break;
            case PrimitiveType.Cylinder: mesh = PropMesh.Cylinder(size); break;
            case PrimitiveType.Sphere: mesh = PropMesh.Sphere; scale = size; break;
            default: {
                var prim = GameObject.CreatePrimitive(shape);
                mesh = prim.GetComponent<MeshFilter>().sharedMesh; scale = size;
                Kill(prim); break;
            }
        }
        return Shape(parent, shape.ToString(), mesh, position, color, euler, solid, scale);
    }

    // A part from any mesh: a turned (lathe) shape, a ring, a star.
    public static GameObject Shape(Transform parent, string name, Mesh mesh, Vector3 position, Color color,
        Vector3 euler = default, bool solid = true, Vector3? scale = null, Finish? finish = null)
    {
        var obj = new GameObject(color == Brass ? BrassPart : name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position; obj.transform.localEulerAngles = euler; obj.transform.localScale = scale ?? Vector3.one;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = finish.HasValue ? Paint(color, finish.Value) : Paint(color);
        // Solid parts can be bumped into and looked at (clues are found by looking); small trim cannot.
        if (solid) obj.AddComponent<BoxCollider>();
        // Shadows are baked, so every part may cast one at no cost while playing; only glowing parts don't.
        renderer.shadowCastingMode = renderer.sharedMaterial.IsKeywordEnabled("_EMISSION")
            ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        return obj;
    }
    public static GameObject Turned(Transform parent, string name, Vector2[] profile, Vector3 position, Color color,
        Vector3 euler = default, bool solid = true, int sides = 20)
    {
        var key = new System.Text.StringBuilder(name);
        foreach (var p in profile) key.Append('|').Append(Mathf.RoundToInt(p.x * 1000)).Append(',').Append(Mathf.RoundToInt(p.y * 1000));
        return Shape(parent, name, PropMesh.Lathe(key.ToString(), profile, sides), position, color, euler, solid);
    }

    // Removes a component in play mode and while baking in the editor.
    internal static void Kill(Object thing) { if (Application.isPlaying) Object.Destroy(thing); else Object.DestroyImmediate(thing); }

    public static GameObject Box(string name, Vector3 position, Vector3 size, Color color)
    {
        var obj = Part(null, PrimitiveType.Cube, position, size, color); obj.name = name; return obj;
    }
    internal static Transform Root(string name, Vector3 position, float yaw = 0)
    {
        var root = new GameObject(name).transform;
        root.position = position; root.eulerAngles = new Vector3(0, yaw, 0);
        return root;
    }

    // A candle in a small brass dish, with a glowing flame and a flickering warm light.
    internal static void Candle(Transform parent, Vector3 position, float height = .16f, bool light = true)
    {
        var c = new GameObject("Candle").transform; c.SetParent(parent, false); c.localPosition = position;
        Turned(c, "Candle dish", new[] { new Vector2(0, 0), new Vector2(.045f, 0), new Vector2(.05f, .008f), new Vector2(.044f, .014f), new Vector2(.03f, .01f), new Vector2(0, .01f) }, Vector3.zero, Silver, default, false, 18);
        Turned(c, "Candle " + height, PropMesh.CandleProfile(.022f, height), new Vector3(0, .01f, 0), Wax, default, false, 14);
        Turned(c, "Flame", PropMesh.FlameProfile(.009f, .04f), new Vector3(0, .015f + height, 0), Flame, default, false, 10);
        if (!light) return;
        var glow = new GameObject("Flame light").AddComponent<Light>();
        glow.transform.SetParent(c, false); glow.transform.localPosition = new Vector3(0, height + .06f, 0);
        glow.type = LightType.Point; glow.range = 2.2f; glow.intensity = .8f; glow.color = new Color(1,.7f,.35f);
        glow.gameObject.AddComponent<Flicker>();
    }

    // Clue 1: a five-pointed brass star on a little stand.
    public static GameObject Star(Vector3 position)
    {
        var root = Root("Brass star", position, 180);
        // A turned wooden plinth, a brass rod and a cast brass star with ridged arms.
        Turned(root, "Plinth", new[] { new Vector2(0,0), new Vector2(.085f,0), new Vector2(.09f,.012f), new Vector2(.07f,.022f), new Vector2(.05f,.03f), new Vector2(.02f,.034f), new Vector2(0,.034f) }, Vector3.zero, DarkWood, default, true, 24);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.09f,0), new Vector3(.014f,.06f,.014f), Brass, default, false);
        Shape(root, "Star face", PropMesh.Star(.13f, .055f, .028f), new Vector3(0,.25f,0), Brass);
        return root.gameObject;
    }

    // Clue 2: a framed star chart hung on the left wall.
    public static GameObject StarChart(Vector3 position)
    {
        var root = Root("Star chart", position, -90);
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(.62f,.5f,.05f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,0,-.03f), new Vector3(.54f,.42f,.02f), new Color(.08f,.10f,.22f), default, false);
        // A few chalk stars and a diamond on the chart.
        Vector2[] dots = { new Vector2(-.18f,.12f), new Vector2(-.05f,.15f), new Vector2(.1f,.08f), new Vector2(.2f,-.1f), new Vector2(-.15f,-.12f) };
        foreach (var d in dots) Part(root, PrimitiveType.Cube, new Vector3(d.x,d.y,-.045f), new Vector3(.02f,.02f,.01f), Wax, new Vector3(0,0,45), false);
        Part(root, PrimitiveType.Cube, new Vector3(.02f,-.02f,-.045f), new Vector3(.06f,.06f,.01f), Silver, new Vector3(0,0,45), false);
        return root.gameObject;
    }

    internal static void SideTable(Vector3 position)
    {
        var table = Root("Side table", position, 0);
        Part(table, PrimitiveType.Cube, new Vector3(0,.5f,0), new Vector3(.7f,.05f,.55f), Wood);
        Part(table, PrimitiveType.Cube, new Vector3(0,.44f,0), new Vector3(.62f,.08f,.47f), DarkWood, default, false);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Turned(table, "Leg", PropMesh.TurnedLegProfile(.03f, .48f), new Vector3(x*.29f,0,z*.21f), DarkWood, default, true, 12);
    }

    // Clue 3: a brass music box with a crank, on its own side table.
    public static GameObject MusicBox(Vector3 position)
    {
        SideTable(position);
        var root = Root("Music box", position + new Vector3(0,.525f,0), -20);
        Part(root, PrimitiveType.Cube, new Vector3(0,.1f,0), new Vector3(.42f,.2f,.3f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,.215f,-.02f), new Vector3(.44f,.03f,.32f), Wood);
        Part(root, PrimitiveType.Cylinder, new Vector3(.24f,.1f,0), new Vector3(.03f,.03f,.03f), Brass, new Vector3(0,0,90));
        Part(root, PrimitiveType.Cube, new Vector3(.27f,.14f,0), new Vector3(.015f,.09f,.015f), Brass, default, false);
        return root.gameObject;
    }

    // Decor only: none of these are clues, so none of them use brass.
    public static void Decor()
    {
        var rug = Root("Rug", new Vector3(0,0,.4f));
        Part(rug, PrimitiveType.Cube, new Vector3(0,.005f,0), new Vector3(3.2f,.01f,2.2f), RugBorder, default, false);
        Part(rug, PrimitiveType.Cube, new Vector3(0,.012f,0), new Vector3(2.9f,.01f,1.9f), Rug, default, false);

        var shelf = Root("Bookshelf", new Vector3(3.8f,0,.2f), 90);
        Part(shelf, PrimitiveType.Cube, new Vector3(0,1,0), new Vector3(1.4f,2,.35f), DarkWood);
        Color[] spines = { new Color(.45f,.15f,.12f), new Color(.15f,.30f,.25f), new Color(.70f,.55f,.25f), new Color(.20f,.22f,.40f), Paper };
        for (int row = 0; row < 3; row++) {
            float x = -.6f;
            for (int b = 0; x < .55f; b++) {
                float width = .06f + (b*7 + row*3) % 5 * .012f, height = .28f + (b*5 + row) % 4 * .03f;
                Part(shelf, PrimitiveType.Cube, new Vector3(x+width/2, .35f+row*.6f+height/2, -.2f), new Vector3(width,height,.25f), spines[(b+row)%spines.Length], default, false);
                x += width + .01f;
            }
        }

        var frame = Root("Sheet music frame", new Vector3(-1.2f,1.6f,-2.98f));
        Part(frame, PrimitiveType.Cube, Vector3.zero, new Vector3(.9f,.6f,.04f), Wood, default, false);
        Part(frame, PrimitiveType.Cube, new Vector3(0,0,.025f), new Vector3(.8f,.5f,.01f), Paper, default, false);
        for (int line = 0; line < 5; line++)
            Part(frame, PrimitiveType.Cube, new Vector3(0,-.1f+line*.05f,.032f), new Vector3(.7f,.006f,.005f), Ink, default, false);

        // Silver stars hanging from the ceiling, swaying a little.
        Vector3[] hangs = { new Vector3(-2.5f,0,1.5f), new Vector3(-1,0,-2), new Vector3(1.8f,0,-.8f), new Vector3(-3,0,-.5f), new Vector3(2.6f,0,1.6f) };
        for (int i = 0; i < hangs.Length; i++) {
            float drop = .4f + i % 3 * .2f;
            var hang = Root("Hanging star", hangs[i] + new Vector3(0,3,0));
            Part(hang, PrimitiveType.Cube, new Vector3(0,-drop/2,0), new Vector3(.006f,drop,.006f), Ink, default, false);
            Shape(hang, "Silver star", PropMesh.Star(.07f, .03f, .014f), new Vector3(0,-drop-.07f,0), Silver, default, false);
            hang.gameObject.AddComponent<Sway>().phase = i * 1.3f;
        }

        // Candles on the table, each with a small warm light.
        for (int i = -1; i <= 1; i += 2) Candle(null, new Vector3(i*.6f,.75f,.75f));
    }

    // ---- The Boathouse ----
    internal static readonly Color Plank = new Color(.55f,.45f,.33f), Water = new Color(.20f,.42f,.62f), Red = new Color(.75f,.16f,.14f),
        White = new Color(.92f,.92f,.88f), Rope = new Color(.70f,.60f,.42f);

    // Clue 1: an oar with brass bands, lying across the table.
    public static GameObject Oar(Vector3 position)
    {
        var root = Root("Oar", position, 15);
        Part(root, PrimitiveType.Cylinder, new Vector3(-.15f,.03f,0), new Vector3(.035f,.55f,.035f), Plank, new Vector3(0,0,90));
        Part(root, PrimitiveType.Cube, new Vector3(.55f,.03f,0), new Vector3(.4f,.015f,.13f), Plank);
        foreach (float x in new[]{-.6f,-.35f,.3f})
            Part(root, PrimitiveType.Cylinder, new Vector3(x,.03f,0), new Vector3(.045f,.02f,.045f), Brass, new Vector3(0,0,90));
        return root.gameObject;
    }

    // Clue 2: a river map in a brass frame on the left wall, with three lock markers.
    public static GameObject RiverMap(Vector3 position)
    {
        var root = Root("River map", position, -90);
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(.7f,.5f,.05f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,0,-.03f), new Vector3(.62f,.42f,.02f), Paper, default, false);
        for (int i = 0; i < 6; i++)
            Part(root, PrimitiveType.Cube, new Vector3(-.25f+i*.1f, .1f*Mathf.Sin(i*1.3f), -.045f), new Vector3(.12f,.03f,.01f), Water, new Vector3(0,0,25*Mathf.Cos(i*1.3f)), false);
        foreach (float x in new[]{-.22f,.02f,.22f})
            Part(root, PrimitiveType.Cube, new Vector3(x,.1f*Mathf.Sin((x+.25f)*13f)+.06f,-.05f), new Vector3(.03f,.03f,.01f), Red, default, false);
        return root.gameObject;
    }

    // Clue 3: a toy rowing boat in a brass cage, on its own side table.
    public static GameObject ToyBoat(Vector3 position)
    {
        SideTable(position);
        var root = Root("Toy boat", position + new Vector3(0,.525f,0), 20);
        Part(root, PrimitiveType.Cube, new Vector3(0,.01f,0), new Vector3(.46f,.02f,.3f), Brass);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Part(root, PrimitiveType.Cube, new Vector3(x*.21f,.15f,z*.13f), new Vector3(.015f,.28f,.015f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,.29f,0), new Vector3(.46f,.02f,.3f), Brass);
        Part(root, PrimitiveType.Sphere, new Vector3(0,.08f,0), new Vector3(.3f,.08f,.12f), Red, default, false);
        Part(root, PrimitiveType.Cube, new Vector3(0,.11f,0), new Vector3(.26f,.02f,.09f), Plank, default, false);
        return root.gameObject;
    }

    public static void BoathouseDecor()
    {
        var rug = Root("Mat", new Vector3(0,0,.4f));
        Part(rug, PrimitiveType.Cube, new Vector3(0,.006f,0), new Vector3(3,.01f,2), new Color(.30f,.36f,.30f), default, false);

        // A life ring on the right wall, red and white.
        var ring = Root("Life ring", new Vector3(3.97f,1.6f,.8f), 90);
        Shape(ring, "Ring", PropMesh.Torus(.25f, .06f), Vector3.zero, White, new Vector3(90,0,0), false);
        for (int i = 0; i < 4; i++) {
            float a = i * 90 + 45;
            var band = Part(ring, PrimitiveType.Cube, Vector3.zero, new Vector3(.128f,.07f,.128f), Red, new Vector3(0,0,a), false);
            band.transform.localPosition = Quaternion.Euler(0,0,a) * new Vector3(.25f,0,0);
        }

        // Rope coils and crates in the corners.
        var coil = Root("Rope coil", new Vector3(-3.3f,0,2.3f));
        for (int i = 0; i < 4; i++)
            Shape(coil, "Rope", PropMesh.Torus(.26f - i*.035f, .028f), new Vector3(0,.028f+i*.05f,0), Rope, default, false);
        var crates = Root("Crates", new Vector3(3.3f,0,2.2f));
        Part(crates, PrimitiveType.Cube, new Vector3(0,.3f,0), new Vector3(.6f,.6f,.6f), Plank);
        Part(crates, PrimitiveType.Cube, new Vector3(-.05f,.8f,.05f), new Vector3(.4f,.4f,.4f), DarkWood, new Vector3(0,20,0));

        // Plank seams along the walls.
        for (int i = 0; i < 6; i++) {
            float y = .4f + i * .45f;
            Part(null, PrimitiveType.Cube, new Vector3(-3.99f,y,0), new Vector3(.01f,.02f,6.2f), DarkWood, default, false);
            Part(null, PrimitiveType.Cube, new Vector3(3.99f,y,0), new Vector3(.01f,.02f,6.2f), DarkWood, default, false);
            Part(null, PrimitiveType.Cube, new Vector3(0,y,-2.99f), new Vector3(7.9f,.02f,.01f), DarkWood, default, false);
        }

        // A lantern over the table, flickering.
        var lantern = Root("Lantern", new Vector3(0,2.5f,.6f));
        Part(lantern, PrimitiveType.Cube, new Vector3(0,.25f,0), new Vector3(.006f,.5f,.006f), Ink, default, false);
        Part(lantern, PrimitiveType.Cube, Vector3.zero, new Vector3(.13f,.19f,.13f), WarmGlass, default, false);
        foreach (float y in new[] { -.11f, .11f }) Part(lantern, PrimitiveType.Cube, new Vector3(0,y,0), new Vector3(.17f,.03f,.17f), DarkWood, default, false);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Part(lantern, PrimitiveType.Cube, new Vector3(x*.07f,0,z*.07f), new Vector3(.012f,.2f,.012f), DarkWood, default, false);
        Shape(lantern, "Handle", PropMesh.Torus(.04f, .006f, 16, 6), new Vector3(0,.15f,0), DarkWood, new Vector3(90,0,0), false);
        var glow = new GameObject("Lantern light").AddComponent<Light>();
        glow.transform.SetParent(lantern, false);
        glow.type = LightType.Point; glow.range = 4; glow.intensity = 1.2f; glow.color = new Color(1,.72f,.4f);
        glow.gameObject.AddComponent<Flicker>();
    }
}
