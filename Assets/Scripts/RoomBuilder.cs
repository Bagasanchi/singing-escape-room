using UnityEngine;

// Turns the scene's plain room into the music room: paints it, cuts the doorway and places the clues.
public static class RoomBuilder
{
    public static readonly Vector3 DoorPosition = new Vector3(1.1f,1.15f,3.1f);

    public struct Layout
    {
        public GameObject Door;
        public GameObject[] Clues;
    }

    public static Layout Build(RoomTheme theme)
    {
        var tableTop = GameObject.Find("Table_Top");
        RoomProps.Init(tableTop.GetComponent<Renderer>().sharedMaterial);
        bool boat = theme == RoomTheme.Boathouse;
        var teal = boat ? new Color(.22f,.29f,.35f) : new Color(.10f,.25f,.28f);
        foreach (string name in new[]{"Wall_Left","Wall_Right","Wall_Front"}) Paint(GameObject.Find(name), teal);
        Paint(GameObject.Find("Floor"), boat ? new Color(.50f,.40f,.29f) : new Color(.42f,.31f,.23f));
        Paint(tableTop, new Color(.49f,.26f,.11f));
        Paint(GameObject.Find("Table_Leg"), new Color(.28f,.15f,.08f));

        // The back wall is replaced by a doorway: two jambs, a lintel and the door itself.
        GameObject.Find("Wall_Back").SetActive(false);
        RoomProps.Box("Left jamb", new Vector3(-1.8f,1.5f,3.1f), new Vector3(4.4f,3,.2f), teal);
        RoomProps.Box("Right jamb", new Vector3(2.9f,1.5f,3.1f), new Vector3(2.2f,3,.2f), teal);
        RoomProps.Box("Lintel", new Vector3(1.1f,2.65f,3.1f), new Vector3(1.4f,.7f,.2f), teal);
        var door = RoomProps.Box("Singing door", DoorPosition, new Vector3(1.4f,2.3f,.18f), new Color(.55f,.32f,.12f));
        RoomProps.Box("Threshold", new Vector3(1.1f,-.1f,4.4f), new Vector3(2.5f,.2f,3), teal);
        RoomProps.Box("Ceiling", new Vector3(0,3.1f,0), new Vector3(8.4f,.2f,6.4f), teal);

        var lamp = new GameObject("Reading light").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.transform.position = new Vector3(0,2.7f,0);
        lamp.range = 10; lamp.intensity = boat ? 3.5f : 5; lamp.color = boat ? new Color(.85f,.9f,1) : new Color(1,.88f,.72f);

        // The scene's "Hint" cube marks where the brass star stands.
        var placeholder = GameObject.Find("Hint");
        var onTable = new Vector3(placeholder.transform.position.x,.75f,placeholder.transform.position.z);
        placeholder.SetActive(false);
        Vector3 onWall = new Vector3(-3.97f,1.45f,-1.7f), onSideTable = new Vector3(2.9f,0,-2.4f);
        // Each room fills the same three spots: the table, the left wall and the side table.
        var clues = boat
            ? new[] { RoomProps.Oar(onTable), RoomProps.RiverMap(onWall), RoomProps.ToyBoat(onSideTable) }
            : new[] { RoomProps.Star(onTable), RoomProps.StarChart(onWall), RoomProps.MusicBox(onSideTable) };
        if (boat) RoomProps.BoathouseDecor(); else RoomProps.Decor();
        return new Layout { Door = door, Clues = clues };
    }

    static void Paint(GameObject obj, Color color) { obj.GetComponent<Renderer>().material.color = color; }
}
