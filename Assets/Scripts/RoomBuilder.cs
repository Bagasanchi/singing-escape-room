using UnityEngine;

// Turns the scene's plain room into the chosen room: paints it, cuts the doorway and places the clues.
public static class RoomBuilder
{
    public static readonly Vector3 DoorPosition = new Vector3(1.1f,1.15f,3.1f);

    public struct Layout
    {
        public GameObject Door;
        public GameObject[] Clues;
    }

    public static Layout Build(RoomCatalog.Room room)
    {
        var tableTop = GameObject.Find("Table_Top");
        RoomProps.Init(tableTop.GetComponent<Renderer>().sharedMaterial);
        var teal = room.Walls;
        // Plaster walls, a plank floor and a rounded table top on a turned pedestal.
        foreach (string name in new[]{"Wall_Left","Wall_Right","Wall_Front"}) Shell(GameObject.Find(name), teal, Finish.Plaster, 0);
        Shell(GameObject.Find("Floor"), room.Floor, Finish.Floor, 0);
        Shell(tableTop, new Color(.49f,.26f,.11f), Finish.Wood, .025f);
        var leg = GameObject.Find("Table_Leg");
        leg.transform.localScale = Vector3.one;
        leg.GetComponent<MeshFilter>().sharedMesh = PropMesh.Lathe("Pedestal", new[] {
            new Vector2(0,-.335f), new Vector2(.28f,-.335f), new Vector2(.29f,-.318f), new Vector2(.2f,-.295f), new Vector2(.08f,-.255f),
            new Vector2(.06f,-.12f), new Vector2(.095f,-.02f), new Vector2(.06f,.08f), new Vector2(.07f,.27f), new Vector2(.13f,.31f),
            new Vector2(.13f,.335f), new Vector2(0,.335f) }, 28);
        leg.GetComponent<Renderer>().sharedMaterial = RoomProps.Paint(new Color(.28f,.15f,.08f), Finish.Wood);
        var legBox = leg.GetComponent<BoxCollider>(); if (legBox) legBox.size = new Vector3(.24f,.67f,.24f);

        // The back wall is replaced by a doorway: two jambs, a lintel and the door itself.
        GameObject.Find("Wall_Back").SetActive(false);
        var plaster = RoomProps.Paint(teal, Finish.Plaster);
        foreach (var piece in new[] {
            RoomProps.Box("Left jamb", new Vector3(-1.8f,1.5f,3.1f), new Vector3(4.4f,3,.2f), teal),
            RoomProps.Box("Right jamb", new Vector3(2.9f,1.5f,3.1f), new Vector3(2.2f,3,.2f), teal),
            RoomProps.Box("Lintel", new Vector3(1.1f,2.65f,3.1f), new Vector3(1.4f,.7f,.2f), teal),
            RoomProps.Box("Threshold", new Vector3(1.1f,-.1f,4.4f), new Vector3(2.5f,.2f,3), teal),
            RoomProps.Box("Ceiling", new Vector3(0,3.1f,0), new Vector3(8.4f,.2f,6.4f), teal) })
            piece.GetComponent<Renderer>().sharedMaterial = plaster;
        var door = Door();

        // The ceiling blocks the scene's sun completely, so it lit nothing indoors but still drew a shadow map
        // of every prop each frame. Switching it off leaves the picture identical and saves that work.
        var sun = GameObject.Find("Directional Light");
        if (sun) sun.SetActive(false);

        var lamp = new GameObject("Reading light").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.transform.position = new Vector3(0,2.7f,0);
        lamp.range = 10; lamp.intensity = room.LightIntensity; lamp.color = room.Light;
        PendantLamp(lamp.transform.position, room.Light);

        // The scene's "Hint" cube marks where the brass star stands.
        var placeholder = GameObject.Find("Hint");
        var onTable = new Vector3(placeholder.transform.position.x,.75f,placeholder.transform.position.z);
        placeholder.SetActive(false);
        Vector3 onWall = new Vector3(-3.97f,1.45f,-1.7f), onSideTable = new Vector3(2.9f,0,-2.4f);
        // Each room fills the same three spots: the table, the left wall and the side table.
        var clues = new[] { room.TableClue(onTable), room.WallClue(onWall), room.SideClue(onSideTable) };
        room.Decor?.Invoke();
        return new Layout { Door = door, Clues = clues };
    }

    // Gives one of the scene's plain shapes (a wall, the floor, the table top) a mesh measured in metres, so its
    // texture is the right size, and the chosen finish. Its collider keeps the same size.
    static void Shell(GameObject obj, Color color, Finish finish, float bevel)
    {
        var t = obj.transform;
        bool plane = obj.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Plane");
        var size = plane ? new Vector3(t.localScale.x * 10, .02f, t.localScale.z * 10) : t.localScale;
        t.localScale = Vector3.one;
        if (plane) {
            t.localPosition += Vector3.down * .01f;
            var meshCollider = obj.GetComponent<MeshCollider>(); if (meshCollider) RoomProps.Kill(meshCollider);
        }
        obj.GetComponent<MeshFilter>().sharedMesh = PropMesh.Box(size, bevel);
        var box = obj.GetComponent<BoxCollider>();
        if (!box) box = obj.AddComponent<BoxCollider>();
        box.size = size; box.center = Vector3.zero;
        obj.GetComponent<Renderer>().sharedMaterial = RoomProps.Paint(color, finish);
    }

    // A panelled wooden door with the brass plate the game talks about. It slides up when it opens.
    static GameObject Door()
    {
        var wood = new Color(.55f,.32f,.12f);
        var door = RoomProps.Box("Singing door", DoorPosition, new Vector3(1.4f,2.3f,.18f), wood);
        door.GetComponent<Renderer>().sharedMaterial = RoomProps.Paint(wood, Finish.Wood);
        var t = door.transform;
        for (int side = -1; side <= 1; side += 2)
            for (int x = -1; x <= 1; x += 2)
                foreach (float y in new[] { -.52f, .5f }) {
                    var panel = RoomProps.Part(t, PrimitiveType.Cube, new Vector3(x * .3f, y, side * .095f), new Vector3(.46f, .86f, .03f), wood * .85f, default, false);
                    panel.GetComponent<Renderer>().sharedMaterial = RoomProps.Paint(wood * .85f, Finish.Wood);
                }
        RoomProps.Part(t, PrimitiveType.Cube, new Vector3(0, .02f, -.105f), new Vector3(.42f, .13f, .012f), RoomProps.Brass, default, false);
        return door;
    }

    // The room's light hangs from the ceiling in a brass shade with a glowing bulb.
    static void PendantLamp(Vector3 at, Color glow)
    {
        var root = new GameObject("Pendant lamp").transform; root.position = at;
        RoomProps.Part(root, PrimitiveType.Cylinder, new Vector3(0, .17f, 0), new Vector3(.008f, .15f, .008f), RoomProps.Ink, default, false);
        var shade = RoomProps.Turned(root, "Shade", new[] {
            new Vector2(0, .15f), new Vector2(.035f, .15f), new Vector2(.05f, .13f), new Vector2(.22f, -.02f), new Vector2(.225f, -.035f),
            new Vector2(.21f, -.03f), new Vector2(.045f, .115f), new Vector2(0, .125f) }, Vector3.zero, RoomProps.Brass, default, false, 32);
        shade.name = "Lamp shade";
        RoomProps.Shape(root, "Bulb", PropMesh.Sphere, new Vector3(0, .02f, 0), glow, default, false, Vector3.one * .09f, Finish.Glow);
        // Neither casts a shadow: the light sits inside them.
        foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
