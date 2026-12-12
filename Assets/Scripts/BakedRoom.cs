using UnityEngine;
using UnityEngine.SceneManagement;

// Sits in a room scene made by Escape Room > Bake Room Lighting. That scene already holds the finished room
// with its lighting baked in, so MusicRoom takes the door and clues from here instead of building them.
public sealed class BakedRoom : MonoBehaviour
{
    public int roomIndex;
    public GameObject door;
    public GameObject[] clues;

    public RoomBuilder.Layout Layout => new RoomBuilder.Layout { Door = door, Clues = clues };
}

// Which scene to load for a room: its baked scene (Room01, Room02 ...) when the build has one,
// otherwise EscapeRoom, which builds the room from code with live lighting.
public static class RoomScenes
{
    public const string Fallback = "EscapeRoom";
    public static string Name(int room) => "Room" + (room + 1).ToString("00");
    public static string Pick(int room) => Application.CanStreamedLevelBeLoaded(Name(room)) ? Name(room) : Fallback;
    public static void Load(int room) => SceneManager.LoadScene(Pick(room));
    public static AsyncOperation LoadAsync(int room) => SceneManager.LoadSceneAsync(Pick(room));
}
