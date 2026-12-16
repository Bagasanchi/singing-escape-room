using System;
using UnityEngine;
using P = RoomProps;

// The rooms in play order. To add a room: make a SongData asset under Resources/Songs, then add an entry here
// with its colours and the three clue props (table, left wall, side table) plus any decor.
public static class RoomCatalog
{
    public class Room
    {
        public string Name, SongPath, Tagline;
        public Color Walls, Floor, Light = new Color(1,.88f,.72f);
        public float LightIntensity = 5;
        public Func<Vector3, GameObject> TableClue, WallClue, SideClue;
        public Action Decor;
    }

    static Vector3 Small => new Vector3(.4f,.22f,.26f);

    public static readonly Room[] Rooms = {
        new Room { Name = "The Music Room", SongPath = SongData.TwinklePath, Tagline = "A quiet study full of stars.",
            Walls = new Color(.10f,.25f,.28f), Floor = new Color(.42f,.31f,.23f),
            TableClue = P.Star, WallClue = P.StarChart, SideClue = P.MusicBox, Decor = P.Decor },
        new Room { Name = "The Boathouse", SongPath = SongData.RowBoatPath, Tagline = "Oars, ropes and the sound of a stream.",
            Walls = new Color(.22f,.29f,.35f), Floor = new Color(.50f,.40f,.29f), Light = new Color(.85f,.9f,1), LightIntensity = 3.5f,
            TableClue = P.Oar, WallClue = P.RiverMap, SideClue = P.ToyBoat, Decor = P.BoathouseDecor },
        new Room { Name = "The Schoolhouse", SongPath = "Songs/MaryHadALittleLamb", Tagline = "Desks, a chalkboard and a bell for class.",
            Walls = new Color(.55f,.42f,.30f), Floor = new Color(.45f,.33f,.22f),
            TableClue = P.SchoolBell, WallClue = p => P.Board("Chalkboard", p, P.Chalk, P.Snow),
            SideClue = p => P.Chest("Lunchbox", p, P.Red, Small), Decor = P.SchoolDecor },
        new Room { Name = "The Bridge Keeper's Office", SongPath = "Songs/LondonBridge", Tagline = "Plans, tools and a crack in the stonework.",
            Walls = new Color(.38f,.37f,.35f), Floor = new Color(.30f,.28f,.26f), Light = new Color(1,.92f,.8f),
            TableClue = P.BridgeModel, WallClue = p => P.Board("City map", p, P.Paper, P.Navy),
            SideClue = p => P.Chest("Toolbox", p, P.Navy, new Vector3(.46f,.2f,.24f)), Decor = P.BridgeOfficeDecor },
        new Room { Name = "The Barn", SongPath = "Songs/OldMacDonald", Tagline = "Hay bales, a ledger and a lot of animals.",
            Walls = new Color(.50f,.16f,.12f), Floor = new Color(.62f,.50f,.30f), Light = new Color(1,.85f,.6f),
            TableClue = P.Cowbell, WallClue = p => P.Board("Farm ledger", p, P.Cream, P.Ink),
            SideClue = p => P.Chest("Feed bin", p, P.Green, new Vector3(.44f,.3f,.3f)), Decor = P.BarnDecor },
        new Room { Name = "The Winter Lodge", SongPath = "Songs/JingleBells", Tagline = "A warm fire while the snow piles up outside.",
            Walls = new Color(.30f,.20f,.14f), Floor = new Color(.40f,.27f,.18f), Light = new Color(1,.8f,.6f), LightIntensity = 4.5f,
            TableClue = P.SleighBells, WallClue = p => P.Board("Race scoreboard", p, P.Fir, P.Snow),
            SideClue = p => P.Chest("Gift chest", p, P.Velvet, new Vector3(.46f,.26f,.28f)), Decor = P.LodgeDecor },
        new Room { Name = "The Green Room", SongPath = "Songs/OdeToJoy", Tagline = "Backstage, minutes before the concert.",
            Walls = new Color(.16f,.30f,.20f), Floor = new Color(.25f,.18f,.14f),
            TableClue = P.Metronome, WallClue = p => P.Board("Concert poster", p, P.Cream, P.Velvet),
            SideClue = p => P.Chest("Music case", p, P.Black, new Vector3(.5f,.14f,.3f)), Decor = P.GreenRoomDecor },
        new Room { Name = "The Old Fort", SongPath = "Songs/YankeeDoodle", Tagline = "Stone walls, a drum and a feather.",
            Walls = new Color(.45f,.43f,.40f), Floor = new Color(.33f,.30f,.27f), Light = new Color(1,.82f,.62f), LightIntensity = 4.5f,
            TableClue = P.FortDrum, WallClue = p => P.Board("Muster roll", p, P.Paper, P.Ink),
            SideClue = p => P.Chest("Powder chest", p, P.DarkWood, new Vector3(.46f,.26f,.3f)), Decor = P.FortDecor },
        new Room { Name = "The Attic", SongPath = "Songs/ItsyBitsySpider", Tagline = "Dust, cobwebs and rain on the roof.",
            Walls = new Color(.36f,.31f,.26f), Floor = new Color(.32f,.25f,.18f), Light = new Color(.85f,.88f,1), LightIntensity = 3.5f,
            TableClue = P.BrassSpider, WallClue = p => P.Board("Weather chart", p, P.Cream, P.Navy),
            SideClue = p => P.Chest("Rain gauge box", p, P.Cardboard, Small), Decor = P.AtticDecor },
        new Room { Name = "The Party Room", SongPath = "Songs/HappyBirthday", Tagline = "Balloons, presents and one last song.",
            Walls = new Color(.45f,.30f,.50f), Floor = new Color(.40f,.30f,.24f), Light = new Color(1,.9f,.85f),
            TableClue = P.Cake, WallClue = p => P.Board("Invitation", p, P.Pink, P.Velvet),
            SideClue = p => P.Chest("Present", p, P.Navy, new Vector3(.36f,.3f,.36f)), Decor = P.PartyDecor },
        new Room { Name = "The Night Studio", SongPath = "Songs/FU", Tagline = "A bedroom studio at three in the morning.",
            Walls = new Color(.14f,.14f,.26f), Floor = new Color(.28f,.22f,.18f), Light = new Color(.82f,.8f,1), LightIntensity = 3.5f,
            TableClue = P.StudioGuitar, WallClue = p => P.Board("Chord chart", p, P.Cream, P.Ink),
            SideClue = p => P.Chest("Cassette case", p, P.Black, new Vector3(.36f,.12f,.24f)), Decor = P.StudioDecor },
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
    public static int ClearedCount() { int n = 0; for (int i = 0; i < RoomCatalog.Rooms.Length; i++) if (Cleared(i)) n++; return n; }
    public static int TotalStars() { int n = 0; for (int i = 0; i < RoomCatalog.Rooms.Length; i++) n += Stars(i); return n; }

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
