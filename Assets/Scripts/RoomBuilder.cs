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
        foreach (string name in new[]{"Wall_Left","Wall_Right","Wall_Front"}) Paint(GameObject.Find(name), teal);
        Paint(GameObject.Find("Floor"), room.Floor);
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

        // The ceiling blocks the scene's sun completely, so it lit nothing indoors but still drew a shadow map
        // of every prop each frame. Switching it off leaves the picture identical and saves that work.
        var sun = GameObject.Find("Directional Light");
        if (sun) sun.SetActive(false);

        var lamp = new GameObject("Reading light").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.transform.position = new Vector3(0,2.7f,0);
        lamp.range = 10; lamp.intensity = room.LightIntensity; lamp.color = room.Light;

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

    static void Paint(GameObject obj, Color color) { obj.GetComponent<Renderer>().sharedMaterial = RoomProps.Paint(color); }
}
