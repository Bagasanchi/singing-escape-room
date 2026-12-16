using UnityEngine;

// Props for rooms 3 to 11. Every clue object has brass parts (which glow); decor never uses brass.
public static partial class RoomProps
{
    internal static readonly Color Stone = new Color(.55f,.53f,.50f), Green = new Color(.20f,.42f,.24f), Chalk = new Color(.14f,.22f,.17f),
        Hay = new Color(.86f,.72f,.35f), Leather = new Color(.40f,.24f,.13f), Pink = new Color(.95f,.62f,.70f), Navy = new Color(.15f,.20f,.40f),
        Black = new Color(.08f,.08f,.09f), Cream = new Color(.95f,.92f,.84f), Snow = new Color(.92f,.95f,1f), Fir = new Color(.10f,.32f,.18f),
        Ember = new Color(1f,.45f,.15f), Velvet = new Color(.45f,.06f,.10f), Cardboard = new Color(.62f,.48f,.32f), Web = new Color(.85f,.85f,.85f);

    // ---- Shared clue shapes ----

    // A brass-framed board on the left wall: a chalkboard, map, poster or chart. Marks are a few rows of "writing".
    public static GameObject Board(string name, Vector3 position, Color paper, Color ink, int rows = 5)
    {
        var root = Root(name, position, -90);
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(.72f,.54f,.05f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,0,-.03f), new Vector3(.64f,.46f,.02f), paper, default, false);
        for (int r = 0; r < rows; r++) {
            float y = .16f - r * .075f;
            for (int w = 0; w < 4; w++) {
                float width = .05f + (r * 3 + w * 5) % 4 * .025f, x = -.26f + w * .14f;
                Part(root, PrimitiveType.Cube, new Vector3(x + width / 2, y, -.042f), new Vector3(width,.014f,.006f), ink, default, false);
            }
        }
        return root.gameObject;
    }

    // A locked container on the side table: brass bands and a three-dial lock on the front.
    public static GameObject Chest(string name, Vector3 position, Color body, Vector3 size)
    {
        SideTable(position);
        var root = Root(name, position + new Vector3(0,.525f,0), -20);
        Part(root, PrimitiveType.Cube, new Vector3(0,size.y/2,0), size, body);
        Part(root, PrimitiveType.Cube, new Vector3(0,size.y+.012f,0), new Vector3(size.x+.02f,.024f,size.z+.02f), body * .8f);
        foreach (float x in new[]{-size.x*.3f, size.x*.3f})
            Part(root, PrimitiveType.Cube, new Vector3(x,size.y/2,0), new Vector3(.03f,size.y+.03f,size.z+.01f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,size.y*.55f,-size.z/2-.008f), new Vector3(.14f,.07f,.012f), Brass);
        for (int i = -1; i <= 1; i++)
            Part(root, PrimitiveType.Cylinder, new Vector3(i*.04f,size.y*.55f,-size.z/2-.02f), new Vector3(.03f,.008f,.03f), Brass, new Vector3(90,0,0), false);
        return root.gameObject;
    }

    // ---- Table clues ----

    public static GameObject SchoolBell(Vector3 p)
    {
        var root = Root("School bell", p);
        Turned(root, "Bell", PropMesh.BellProfile(.11f, .2f), Vector3.zero, Brass, default, true, 28);
        Turned(root, "Handle", new[] { new Vector2(0,0), new Vector2(.02f,0), new Vector2(.016f,.03f), new Vector2(.022f,.1f), new Vector2(.028f,.13f), new Vector2(.02f,.155f), new Vector2(0,.16f) }, new Vector3(0,.19f,0), Wood, default, true, 14);
        return root.gameObject;
    }

    public static GameObject BridgeModel(Vector3 p)
    {
        var root = Root("Bridge model", p, 10);
        foreach (float x in new[]{-.25f,.25f})
            Part(root, PrimitiveType.Cube, new Vector3(x,.07f,0), new Vector3(.07f,.14f,.12f), Stone);
        // The deck has cracked in the middle and sags.
        Part(root, PrimitiveType.Cube, new Vector3(-.17f,.15f,0), new Vector3(.36f,.025f,.14f), Brass, new Vector3(0,0,-6));
        Part(root, PrimitiveType.Cube, new Vector3(.17f,.15f,0), new Vector3(.36f,.025f,.14f), Brass, new Vector3(0,0,6));
        Part(root, PrimitiveType.Cube, new Vector3(0,.01f,0), new Vector3(.7f,.02f,.2f), Water, default, false);
        return root.gameObject;
    }

    public static GameObject Cowbell(Vector3 p)
    {
        var root = Root("Cowbell", p, 30);
        Part(root, PrimitiveType.Cube, new Vector3(0,.09f,0), new Vector3(.13f,.17f,.1f), Brass);
        Part(root, PrimitiveType.Sphere, new Vector3(0,.01f,0), new Vector3(.04f,.04f,.04f), DarkWood, default, false);
        Part(root, PrimitiveType.Cube, new Vector3(0,.2f,0), new Vector3(.05f,.06f,.03f), Leather);
        Part(root, PrimitiveType.Cube, new Vector3(.2f,.008f,0), new Vector3(.4f,.012f,.04f), Leather, default, false);
        return root.gameObject;
    }

    public static GameObject SleighBells(Vector3 p)
    {
        var root = Root("Sleigh bells", p, 20);
        Part(root, PrimitiveType.Cube, new Vector3(0,.01f,0), new Vector3(.75f,.02f,.06f), Leather);
        for (int i = 0; i < 6; i++)
            Part(root, PrimitiveType.Sphere, new Vector3(-.3f+i*.12f,.045f,0), new Vector3(.07f,.07f,.07f), Brass);
        return root.gameObject;
    }

    public static GameObject Metronome(Vector3 p)
    {
        var root = Root("Metronome", p, 180);
        Part(root, PrimitiveType.Cube, new Vector3(0,.02f,0), new Vector3(.18f,.04f,.12f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(0,.15f,.01f), new Vector3(.12f,.24f,.08f), DarkWood);
        Part(root, PrimitiveType.Cube, new Vector3(.02f,.17f,-.035f), new Vector3(.012f,.24f,.01f), Brass, new Vector3(0,0,-12));
        return root.gameObject;
    }

    public static GameObject FortDrum(Vector3 p)
    {
        var root = Root("Drum", p);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.1f,0), new Vector3(.3f,.1f,.3f), Red);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.2f,0), new Vector3(.31f,.01f,.31f), Brass);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.005f,0), new Vector3(.31f,.01f,.31f), Brass);
        Part(root, PrimitiveType.Cube, new Vector3(.25f,.02f,.1f), new Vector3(.3f,.015f,.015f), Wood, new Vector3(0,30,0), false);
        Part(root, PrimitiveType.Cube, new Vector3(.25f,.02f,-.05f), new Vector3(.3f,.015f,.015f), Wood, new Vector3(0,-20,0), false);
        Part(root, PrimitiveType.Cube, new Vector3(-.12f,.26f,0), new Vector3(.02f,.14f,.04f), White, new Vector3(0,0,25), false);
        return root.gameObject;
    }

    public static GameObject BrassSpider(Vector3 p)
    {
        var root = Root("Brass spider", p, 30);
        Part(root, PrimitiveType.Sphere, new Vector3(0,.05f,0), new Vector3(.12f,.08f,.14f), Brass);
        Part(root, PrimitiveType.Sphere, new Vector3(0,.04f,-.1f), new Vector3(.07f,.06f,.07f), Brass);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
                Part(root, PrimitiveType.Cube, new Vector3(side*.1f,.03f,-.06f+i*.045f), new Vector3(.13f,.012f,.012f), Brass, new Vector3(0,side*(i*15-25),side*-20), false);
        return root.gameObject;
    }

    public static GameObject Cake(Vector3 p)
    {
        var root = Root("Birthday cake", p);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.01f,0), new Vector3(.46f,.01f,.46f), Brass);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.09f,0), new Vector3(.38f,.07f,.38f), Pink);
        Part(root, PrimitiveType.Cylinder, new Vector3(0,.165f,0), new Vector3(.39f,.01f,.39f), Cream, default, false);
        for (int i = 0; i < 5; i++) {
            var at = Quaternion.Euler(0, i * 72, 0) * new Vector3(.12f,0,0);
            Part(root, PrimitiveType.Cylinder, at + new Vector3(0,.18f,0), new Vector3(.03f,.01f,.03f), Brass, default, false);
            Turned(root, "Candle", PropMesh.CandleProfile(.007f, .07f), at + new Vector3(0,.19f,0), Pink * 1.1f, default, false, 8);
            Turned(root, "Flame", PropMesh.FlameProfile(.006f, .028f), at + new Vector3(0,.265f,0), Flame, default, false, 8);
        }
        return root.gameObject;
    }

    // Room 11: an acoustic guitar with a brass capo and brass tuning pegs, lying flat on the desk.
    public static GameObject StudioGuitar(Vector3 p)
    {
        var root = Root("Acoustic guitar", p, 25);
        Part(root, PrimitiveType.Sphere, new Vector3(-.2f,.045f,0), new Vector3(.34f,.08f,.3f), Wood);
        Part(root, PrimitiveType.Sphere, new Vector3(-.02f,.045f,0), new Vector3(.26f,.075f,.23f), Wood);
        Part(root, PrimitiveType.Cylinder, new Vector3(-.06f,.086f,0), new Vector3(.075f,.002f,.075f), Black, default, false);
        Part(root, PrimitiveType.Cube, new Vector3(-.25f,.088f,0), new Vector3(.03f,.012f,.1f), DarkWood, default, false);
        Part(root, PrimitiveType.Cube, new Vector3(.22f,.07f,0), new Vector3(.32f,.025f,.045f), DarkWood);
        Part(root, PrimitiveType.Cube, new Vector3(.43f,.07f,0), new Vector3(.1f,.022f,.065f), DarkWood);
        for (int i = 0; i < 3; i++)
            foreach (float z in new[]{-.042f,.042f})
                Part(root, PrimitiveType.Cylinder, new Vector3(.4f+i*.03f,.07f,z), new Vector3(.014f,.01f,.014f), Brass, new Vector3(90,0,0), false);
        Part(root, PrimitiveType.Cube, new Vector3(.12f,.085f,0), new Vector3(.022f,.045f,.065f), Brass);
        for (int i = 0; i < 6; i++)
            Part(root, PrimitiveType.Cube, new Vector3(.065f,.092f,-.02f+i*.008f), new Vector3(.63f,.002f,.002f), Silver, default, false);
        return root.gameObject;
    }

    // ---- Decor ----

    static void Desk(Vector3 p)
    {
        var d = Root("Desk", p);
        Part(d, PrimitiveType.Cube, new Vector3(0,.55f,0), new Vector3(.7f,.04f,.45f), Wood);
        foreach (var leg in new[]{ new Vector3(-.3f,.27f,-.18f), new Vector3(.3f,.27f,-.18f), new Vector3(-.3f,.27f,.18f), new Vector3(.3f,.27f,.18f) })
            Part(d, PrimitiveType.Cube, leg, new Vector3(.04f,.54f,.04f), DarkWood, default, false);
        Part(d, PrimitiveType.Cube, new Vector3(0,.3f,-.42f), new Vector3(.4f,.04f,.35f), Wood);
    }

    public static void SchoolDecor()
    {
        Desk(new Vector3(-2.4f,0,1.6f)); Desk(new Vector3(-1.2f,0,1.8f)); Desk(new Vector3(2.2f,0,.4f));
        var globe = Root("Globe", new Vector3(-2.4f,.57f,1.6f));
        Part(globe, PrimitiveType.Cylinder, new Vector3(0,.06f,0), new Vector3(.02f,.06f,.02f), DarkWood, default, false);
        Part(globe, PrimitiveType.Sphere, new Vector3(0,.2f,0), new Vector3(.18f,.18f,.18f), Water, default, false);
        Shape(globe, "Meridian", PropMesh.Torus(.1f, .006f, 24, 6), new Vector3(0,.2f,0), Silver, new Vector3(90,0,23), false);
        var apple = Root("Apple", new Vector3(-1.2f,.61f,1.8f));
        Part(apple, PrimitiveType.Sphere, Vector3.zero, new Vector3(.085f,.075f,.085f), Red, default, false);
        Part(apple, PrimitiveType.Cylinder, new Vector3(0,.045f,0), new Vector3(.006f,.012f,.006f), DarkWood, new Vector3(0,0,12), false);
        // An alphabet strip along the front wall.
        Color[] strip = { Red, Hay, Water, Green, Pink };
        for (int i = 0; i < 16; i++)
            Part(null, PrimitiveType.Cube, new Vector3(-3.6f+i*.48f,2.5f,-2.98f), new Vector3(.36f,.3f,.01f), strip[i % strip.Length], default, false);
    }

    public static void BridgeOfficeDecor()
    {
        var bricks = Root("Bricks", new Vector3(-3.2f,0,2.2f));
        for (int i = 0; i < 9; i++)
            Part(bricks, PrimitiveType.Cube, new Vector3((i % 3) * .22f, .05f + (i / 3) * .1f, 0), new Vector3(.2f,.09f,.1f), new Color(.62f,.27f,.20f));
        var clock = Root("Wall clock", new Vector3(1.2f,2.1f,-2.97f));
        Part(clock, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.6f,.02f,.6f), Cream, new Vector3(90,0,0), false);
        Part(clock, PrimitiveType.Cube, new Vector3(0,.09f,.02f), new Vector3(.02f,.18f,.01f), Ink, default, false);
        Part(clock, PrimitiveType.Cube, new Vector3(.06f,0,.02f), new Vector3(.13f,.02f,.01f), Ink, default, false);
        var postbox = Root("Post box", new Vector3(3.4f,0,2.3f));
        Part(postbox, PrimitiveType.Cylinder, new Vector3(0,.55f,0), new Vector3(.4f,.55f,.4f), Red);
        Part(postbox, PrimitiveType.Sphere, new Vector3(0,1.1f,0), new Vector3(.42f,.2f,.42f), Red, default, false);
        var lamp = Root("Drafting lamp", new Vector3(-.6f,.75f,.85f));
        Part(lamp, PrimitiveType.Cylinder, new Vector3(0,.15f,0), new Vector3(.02f,.15f,.02f), Black, default, false);
        Part(lamp, PrimitiveType.Sphere, new Vector3(0,.3f,-.05f), new Vector3(.12f,.08f,.12f), Green, default, false);
    }

    public static void BarnDecor()
    {
        Vector3[] bales = { new Vector3(-3.2f,0,2.2f), new Vector3(-2.4f,0,2.4f), new Vector3(-3.1f,.4f,2.3f), new Vector3(3.2f,0,1.5f), new Vector3(3.3f,0,.6f) };
        foreach (var b in bales) Part(Root("Hay bale", b), PrimitiveType.Cube, new Vector3(0,.2f,0), new Vector3(.8f,.4f,.5f), Hay);
        for (int i = 0; i < 4; i++) {
            var fence = Root("Fence", new Vector3(-3.2f+i*.9f,0,-2.6f));
            Part(fence, PrimitiveType.Cube, new Vector3(0,.4f,0), new Vector3(.08f,.8f,.08f), Wood);
            Part(fence, PrimitiveType.Cube, new Vector3(.45f,.55f,0), new Vector3(.9f,.08f,.04f), Wood, default, false);
            Part(fence, PrimitiveType.Cube, new Vector3(.45f,.3f,0), new Vector3(.9f,.08f,.04f), Wood, default, false);
        }
        var can = Root("Milk can", new Vector3(2.2f,0,2.4f));
        Turned(can, "Churn", PropMesh.VaseProfile(.16f, .6f), Vector3.zero, Silver, default, true, 24);
        Part(can, PrimitiveType.Cylinder, new Vector3(0,.61f,0), new Vector3(.13f,.02f,.13f), Silver, default, false);
        Shape(can, "Handle", PropMesh.Torus(.05f, .008f, 16, 6), new Vector3(0,.45f,.0f), Silver, new Vector3(0,0,90), false);
    }

    public static void LodgeDecor()
    {
        var fire = Root("Fireplace", new Vector3(3.85f,0,.6f), 90);
        Part(fire, PrimitiveType.Cube, new Vector3(0,.6f,0), new Vector3(1.4f,1.2f,.3f), Stone);
        Part(fire, PrimitiveType.Cube, new Vector3(0,.35f,-.13f), new Vector3(.8f,.6f,.06f), Black, default, false);
        Part(fire, PrimitiveType.Cube, new Vector3(0,.12f,-.18f), new Vector3(.5f,.1f,.15f), Ember, default, false);
        var glow = new GameObject("Fire light").AddComponent<Light>();
        glow.transform.SetParent(fire, false); glow.transform.localPosition = new Vector3(0,.4f,-.5f);
        glow.type = LightType.Point; glow.range = 4; glow.intensity = 1.6f; glow.color = new Color(1,.55f,.25f);
        glow.gameObject.AddComponent<Flicker>();
        var window = Root("Snowy window", new Vector3(-1.2f,1.6f,-2.97f));
        Part(window, PrimitiveType.Cube, Vector3.zero, new Vector3(1,.8f,.04f), Wood, default, false);
        Part(window, PrimitiveType.Cube, new Vector3(0,0,.025f), new Vector3(.9f,.7f,.01f), new Color(.55f,.70f,.90f), default, false);
        Part(window, PrimitiveType.Cube, new Vector3(0,-.28f,.032f), new Vector3(.9f,.14f,.01f), Snow, default, false);
        var tree = Root("Fir tree", new Vector3(-3.2f,0,2.2f));
        Part(tree, PrimitiveType.Cylinder, new Vector3(0,.15f,0), new Vector3(.1f,.15f,.1f), DarkWood, default, false);
        // Four drooping tiers of branches and a little silver star on top.
        for (int i = 0; i < 4; i++) {
            float r = .5f - i * .1f, h = .55f - i * .06f;
            Turned(tree, "Tier", new[] { new Vector2(0, 0), new Vector2(r * .7f, 0), new Vector2(r, -.04f), new Vector2(r * .92f, h * .2f), new Vector2(r * .35f, h * .8f), new Vector2(0, h) },
                new Vector3(0, .3f + i * .33f, 0), Fir, new Vector3(0, i * 22, 0), i == 0, 14);
        }
        Shape(tree, "Tree star", PropMesh.Star(.07f, .03f, .015f), new Vector3(0, 1.62f, 0), Silver, default, false);
    }

    public static void GreenRoomDecor()
    {
        var piano = Root("Piano", new Vector3(3.5f,0,1.4f), 90);
        Part(piano, PrimitiveType.Cube, new Vector3(0,.6f,0), new Vector3(1.5f,1.2f,.5f), Black);
        Part(piano, PrimitiveType.Cube, new Vector3(0,.75f,-.35f), new Vector3(1.3f,.05f,.25f), Black, default, false);
        Part(piano, PrimitiveType.Cube, new Vector3(0,.78f,-.4f), new Vector3(1.25f,.02f,.14f), Cream, default, false);
        for (int i = 0; i < 3; i++) {
            var stand = Root("Music stand", new Vector3(-3f+i*.8f,0,2.3f), 180);
            Part(stand, PrimitiveType.Cylinder, new Vector3(0,.5f,0), new Vector3(.03f,.5f,.03f), Black, default, false);
            Part(stand, PrimitiveType.Cube, new Vector3(0,1.1f,0), new Vector3(.45f,.32f,.02f), Black, new Vector3(-15,0,0), false);
        }
        for (int i = 0; i < 8; i++)
            Part(null, PrimitiveType.Cube, new Vector3(-3.6f+i*1.03f,1.5f,-2.96f), new Vector3(.55f,3,.04f), Velvet * (i % 2 == 0 ? 1 : .8f), default, false);
        var bust = Root("Bust", new Vector3(-3.3f,0,-.3f));
        Turned(bust, "Column", new[] { new Vector2(0,0), new Vector2(.2f,0), new Vector2(.2f,.06f), new Vector2(.16f,.1f), new Vector2(.13f,.14f), new Vector2(.13f,.86f), new Vector2(.16f,.9f), new Vector2(.2f,.94f), new Vector2(.2f,1f), new Vector2(0,1f) }, Vector3.zero, Cream, default, true, 24);
        Turned(bust, "Shoulders", new[] { new Vector2(0,0), new Vector2(.09f,0), new Vector2(.15f,.05f), new Vector2(.14f,.1f), new Vector2(.06f,.14f), new Vector2(0,.15f) }, new Vector3(0,1f,0), White, default, false, 18);
        Part(bust, PrimitiveType.Sphere, new Vector3(0,1.25f,0), new Vector3(.18f,.23f,.2f), White, default, false);
    }

    public static void FortDecor()
    {
        var cannon = Root("Cannon", new Vector3(3.2f,0,1.2f), -60);
        Part(cannon, PrimitiveType.Cube, new Vector3(0,.2f,0), new Vector3(.4f,.25f,.7f), Wood);
        Turned(cannon, "Barrel", new[] { new Vector2(0,-.42f), new Vector2(.08f,-.45f), new Vector2(.11f,-.4f), new Vector2(.1f,-.32f), new Vector2(.085f,.3f), new Vector2(.1f,.36f), new Vector2(.1f,.43f), new Vector2(.06f,.45f), new Vector2(0,.43f) }, new Vector3(0,.42f,.15f), Black, new Vector3(80,0,0), true, 22);
        foreach (float x in new[]{-.22f,.22f})
            Part(cannon, PrimitiveType.Cylinder, new Vector3(x,.17f,0), new Vector3(.34f,.03f,.34f), DarkWood, new Vector3(0,0,90), false);
        // A flag on the front wall: stripes and a blue corner.
        for (int i = 0; i < 7; i++)
            Part(null, PrimitiveType.Cube, new Vector3(-1.2f,1.95f-i*.08f,-2.97f), new Vector3(1.2f,.08f,.01f), i % 2 == 0 ? Red : White, default, false);
        Part(null, PrimitiveType.Cube, new Vector3(-1.56f,1.83f,-2.96f), new Vector3(.48f,.32f,.01f), Navy, default, false);
        for (int i = 0; i < 3; i++)
        {
            var barrel = Root("Barrel", new Vector3(-3.2f+i*.55f,0,2.3f), i * 40);
            Turned(barrel, "Staves", PropMesh.BarrelProfile(.23f, .7f), Vector3.zero, Wood, default, true, 22);
            foreach (float y in new[] { .1f, .6f }) Shape(barrel, "Hoop", PropMesh.Torus(.21f, .012f, 28, 6), new Vector3(0,y,0), Black, default, false);
            foreach (float y in new[] { .25f, .45f }) Shape(barrel, "Hoop", PropMesh.Torus(.228f, .01f, 28, 6), new Vector3(0,y,0), Black, default, false);
        }
    }

    public static void AtticDecor()
    {
        Vector3[] boxes = { new Vector3(-3.2f,0,2.2f), new Vector3(-2.5f,0,2.4f), new Vector3(-3.1f,.5f,2.2f), new Vector3(3.3f,0,1.2f) };
        foreach (var b in boxes) Part(Root("Box", b), PrimitiveType.Cube, new Vector3(0,.25f,0), new Vector3(.6f,.5f,.6f), Cardboard);
        // Cobwebs in two corners.
        foreach (var corner in new[]{ new Vector3(-3.9f,2.85f,-2.9f), new Vector3(3.9f,2.85f,2.9f) })
            for (int i = 0; i < 4; i++)
                Part(null, PrimitiveType.Cube, corner, new Vector3(.006f,.9f,.006f), Web, new Vector3(0,45,i*22-33), false);
        var window = Root("Round window", new Vector3(1.2f,1.9f,-2.97f));
        Part(window, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.7f,.02f,.7f), Wood, new Vector3(90,0,0), false);
        Part(window, PrimitiveType.Cylinder, new Vector3(0,0,.015f), new Vector3(.6f,.02f,.6f), new Color(.65f,.80f,.95f), new Vector3(90,0,0), false);
        var trunk = Root("Trunk", new Vector3(3.2f,0,2.2f));
        Part(trunk, PrimitiveType.Cube, new Vector3(0,.25f,0), new Vector3(.9f,.5f,.5f), Leather);
    }

    public static void PartyDecor()
    {
        Color[] colors = { Red, Hay, Water, Pink, Green };
        for (int i = 0; i < 9; i++) {
            var at = new Vector3(-3.3f + (i * 37 % 70) / 10f, 0, -2.4f + (i * 53 % 50) / 10f);
            var balloon = Root("Balloon", at + new Vector3(0,2.3f + i % 3 * .15f,0));
            Turned(balloon, "Balloon", PropMesh.BalloonProfile(.14f, .36f), new Vector3(0,-.2f,0), colors[i % colors.Length], default, false, 16);
            Part(balloon, PrimitiveType.Cube, new Vector3(0,-.45f,0), new Vector3(.006f,.6f,.006f), White, default, false);
            balloon.gameObject.AddComponent<Sway>().phase = i;
        }
        // Bunting along the front wall.
        for (int i = 0; i < 14; i++)
            Part(null, PrimitiveType.Cube, new Vector3(-3.5f+i*.55f,2.55f,-2.97f), new Vector3(.22f,.22f,.01f), colors[i % colors.Length], new Vector3(0,0,45), false);
        for (int i = 0; i < 3; i++) {
            var gift = Root("Present", new Vector3(-3.2f+i*.6f,0,2.3f), i * 25);
            Part(gift, PrimitiveType.Cube, new Vector3(0,.18f,0), new Vector3(.36f,.36f,.36f), colors[(i+2) % colors.Length]);
            Part(gift, PrimitiveType.Cube, new Vector3(0,.18f,0), new Vector3(.38f,.37f,.06f), White, default, false);
        }
    }

    // Room 11: a bedroom studio late at night. A bed, an amp, fairy lights and one bright star in the window.
    public static void StudioDecor()
    {
        var bed = Root("Bed", new Vector3(-3.1f,0,1.55f));
        Part(bed, PrimitiveType.Cube, new Vector3(0,.12f,0), new Vector3(1.05f,.24f,1.95f), DarkWood);
        Part(bed, PrimitiveType.Cube, new Vector3(0,.33f,0), new Vector3(1f,.2f,1.9f), White);
        Part(bed, PrimitiveType.Cube, new Vector3(0,.45f,-.3f), new Vector3(1.04f,.05f,1.2f), Navy, default, false);
        Part(bed, PrimitiveType.Cube, new Vector3(0,.48f,.68f), new Vector3(.7f,.1f,.34f), Cream, default, false);
        var amp = Root("Amp", new Vector3(3.4f,0,1.3f), -70);
        Part(amp, PrimitiveType.Cube, new Vector3(0,.22f,0), new Vector3(.5f,.44f,.28f), Black);
        Part(amp, PrimitiveType.Cube, new Vector3(0,.19f,-.145f), new Vector3(.42f,.3f,.01f), Ink, default, false);
        Part(amp, PrimitiveType.Cube, new Vector3(0,.4f,-.145f), new Vector3(.42f,.05f,.012f), Silver, default, false);
        // Fairy lights hanging in a slack curve along the front wall.
        for (int i = 0; i < 14; i++) {
            float x = -3.6f + i * .55f, sag = Mathf.Abs(Mathf.Sin(i * .9f)) * .12f;
            Part(null, PrimitiveType.Sphere, new Vector3(x,2.62f-sag,-2.95f), new Vector3(.05f,.05f,.05f), WarmGlass, default, false);
        }
        // A window onto the night sky, with the morning star low in it.
        var window = Root("Night window", new Vector3(1.6f,1.8f,-2.97f));
        Part(window, PrimitiveType.Cube, Vector3.zero, new Vector3(1f,.8f,.04f), Wood, default, false);
        Part(window, PrimitiveType.Cube, new Vector3(0,0,.025f), new Vector3(.88f,.68f,.02f), Navy * .5f, default, false);
        Part(window, PrimitiveType.Cube, new Vector3(0,0,.04f), new Vector3(.03f,.68f,.02f), Wood, default, false);
        Shape(window, "Morning star", PropMesh.Star(.04f, .016f, .008f), new Vector3(.22f,-.12f,.05f), WarmGlass, default, false);
        // Two posters beside the bed.
        Part(null, PrimitiveType.Cube, new Vector3(-3.97f,1.6f,1.2f), new Vector3(.02f,.6f,.42f), Velvet, default, false);
        Part(null, PrimitiveType.Cube, new Vector3(-3.97f,1.55f,2.0f), new Vector3(.02f,.5f,.36f), Water, default, false);
    }
}
