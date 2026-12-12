using UnityEngine;

// Builds the room's props from tinted primitives: the three brass clue objects and the decor around them.
public static partial class RoomProps
{
    public static readonly Color Brass = new Color(.93f,.65f,.22f);
    internal static readonly Color Wood = new Color(.36f,.20f,.09f), DarkWood = new Color(.22f,.12f,.06f),
        Paper = new Color(.93f,.88f,.76f), Ink = new Color(.16f,.14f,.13f), Rug = new Color(.45f,.12f,.14f),
        RugBorder = new Color(.78f,.58f,.30f), Silver = new Color(.75f,.78f,.85f), Wax = new Color(.96f,.92f,.82f);
    static Material baseMaterial;
    // Brass parts carry this name so the room can make clue objects glow.
    public const string BrassPart = "Brass";

    // One material per colour, shared by every part painted that colour. Giving each part its own copy
    // made over a hundred materials per room for the graphics card to switch between.
    static readonly System.Collections.Generic.Dictionary<Color, Material> palette = new System.Collections.Generic.Dictionary<Color, Material>();

    public static void Init(Material material)
    {
        // In the editor (when baking) the materials become saved assets, so they must not be destroyed.
        if (Application.isPlaying) foreach (var old in palette.Values) if (old) Object.Destroy(old);
        palette.Clear();
        baseMaterial = material;
    }

    public static Material Paint(Color color)
    {
        if (!palette.TryGetValue(color, out var material) || !material) {
            material = new Material(baseMaterial) { color = color, name = "Paint " + ColorUtility.ToHtmlStringRGB(color) };
            palette[color] = material;
        }
        return material;
    }

    public static GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 size, Color color,
        Vector3 euler = default, bool solid = true)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position; obj.transform.localEulerAngles = euler; obj.transform.localScale = size;
        var renderer = obj.GetComponent<Renderer>();
        renderer.sharedMaterial = Paint(color);
        if (color == Brass) obj.name = BrassPart;
        if (!solid) {
            // Small trim and decor: no collider, and no shadow, which saves a draw per light.
            Kill(obj.GetComponent<Collider>());
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return obj;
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

    // Clue 1: a five-pointed brass star on a little stand.
    public static GameObject Star(Vector3 position)
    {
        var root = Root("Brass star", position, 180);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.01f,0), new Vector3(.16f,.01f,.12f), DarkWood);
        Part(root, PrimitiveType.Cube, new Vector3(0,.08f,0), new Vector3(.02f,.14f,.02f), Brass, default, false);
        var face = new GameObject("Star face").transform;
        face.SetParent(root, false); face.localPosition = new Vector3(0,.22f,0);
        Part(face, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.1f,.012f,.1f), Brass, new Vector3(90,0,0));
        for (int i = 0; i < 5; i++) {
            float angle = i * 72;
            var ray = Part(face, PrimitiveType.Cube, Vector3.zero, new Vector3(.055f,.1f,.022f), Brass, new Vector3(0,0,angle));
            ray.transform.localPosition = Quaternion.Euler(0,0,angle) * new Vector3(0,.075f,0);
        }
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
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Part(table, PrimitiveType.Cube, new Vector3(x*.3f,.24f,z*.22f), new Vector3(.05f,.48f,.05f), DarkWood);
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
            Part(hang, PrimitiveType.Cube, new Vector3(0,-drop,0), new Vector3(.1f,.1f,.02f), Silver, new Vector3(0,0,45), false);
            Part(hang, PrimitiveType.Cube, new Vector3(0,-drop,0), new Vector3(.1f,.1f,.02f), Silver, default, false);
            hang.gameObject.AddComponent<Sway>().phase = i * 1.3f;
        }

        // Candles on the table, each with a small warm light.
        for (int i = -1; i <= 1; i += 2) {
            var candle = Root("Candle", new Vector3(i*.6f,.75f,.75f));
            Part(candle, PrimitiveType.Cylinder, new Vector3(0,.08f,0), new Vector3(.05f,.08f,.05f), Wax, default, false);
            Part(candle, PrimitiveType.Sphere, new Vector3(0,.19f,0), new Vector3(.025f,.04f,.025f), new Color(1,.75f,.3f), default, false);
            var glow = new GameObject("Flame light").AddComponent<Light>();
            glow.transform.SetParent(candle, false); glow.transform.localPosition = new Vector3(0,.25f,0);
            glow.type = LightType.Point; glow.range = 2.2f; glow.intensity = .8f; glow.color = new Color(1,.7f,.35f);
            glow.gameObject.AddComponent<Flicker>();
        }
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
        for (int i = 0; i < 12; i++) {
            float a = i * 30;
            var piece = Part(ring, PrimitiveType.Cube, Vector3.zero, new Vector3(.17f,.08f,.08f), i % 3 == 0 ? Red : White, new Vector3(0,0,a+90), false);
            piece.transform.localPosition = Quaternion.Euler(0,0,a) * new Vector3(.25f,0,0);
        }

        // Rope coils and crates in the corners.
        for (int i = 0; i < 3; i++)
            Part(Root("Rope coil", new Vector3(-3.3f,0,2.3f)), PrimitiveType.Cylinder, new Vector3(0,.03f+i*.05f,0), new Vector3(.6f-i*.1f,.025f,.6f-i*.1f), Rope, default, false);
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
        Part(lantern, PrimitiveType.Cube, Vector3.zero, new Vector3(.16f,.22f,.16f), new Color(1,.8f,.45f), default, false);
        var glow = new GameObject("Lantern light").AddComponent<Light>();
        glow.transform.SetParent(lantern, false);
        glow.type = LightType.Point; glow.range = 4; glow.intensity = 1.2f; glow.color = new Color(1,.72f,.4f);
        glow.gameObject.AddComponent<Flicker>();
    }
}
