using UnityEngine;

public enum RoomTheme { MusicRoom, Boathouse }

// The rooms in play order. To add a room: make a SongData asset under Resources/Songs and add a line here.
public static class RoomCatalog
{
    public struct Room
    {
        public string Name, SongPath;
        public RoomTheme Theme;
    }

    public static readonly Room[] Rooms = {
        new Room { Name = "The Music Room", SongPath = SongData.TwinklePath, Theme = RoomTheme.MusicRoom },
        new Room { Name = "The Boathouse", SongPath = SongData.RowBoatPath, Theme = RoomTheme.Boathouse },
    };
}

// What carries over when the scene reloads for the next room or a retry.
public static class GameSession
{
    public static int Room;
    public static bool ShowTitle = true;
}

// Best result per room, kept between sessions.
public static class RoomRecords
{
    static string Key(int room, string what) => "room." + room + "." + what;
    public static int Stars(int room) => PlayerPrefs.GetInt(Key(room, "stars"), 0);
    public static float BestTimeLeft(int room) => PlayerPrefs.GetFloat(Key(room, "best"), -1);
    public static bool Cleared(int room) => Stars(room) > 0;
    // A room is open once the one before it has been cleared.
    public static bool Unlocked(int room) => room == 0 || Cleared(room - 1);

    // Saves a clear. Returns true when it beats the old record (more stars, or same stars and more time left).
    public static bool Record(int room, int stars, float timeLeft)
    {
        int oldStars = Stars(room); float oldTime = BestTimeLeft(room);
        bool better = stars > oldStars || (stars == oldStars && timeLeft > oldTime);
        if (!better) return false;
        PlayerPrefs.SetInt(Key(room, "stars"), stars);
        PlayerPrefs.SetFloat(Key(room, "best"), timeLeft);
        PlayerPrefs.Save();
        return true;
    }
}
