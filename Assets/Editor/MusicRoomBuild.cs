using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;

public static class MusicRoomBuild
{
    public static void Windows()
    {
        foreach(var room in RoomCatalog.Rooms) {
            var asset=Resources.Load<SongData>(room.SongPath);
            if(asset==null) throw new Exception("Song asset missing at Resources/"+room.SongPath);
            if(asset.Problem().Length>0) throw new Exception(room.Name+" song "+asset.Problem());
            if(!asset.IsCode(asset.lockCode)) throw new Exception(room.Name+" lock rejects its own code");
            if(asset.PhraseCount(asset.NoteCount)<1) throw new Exception(room.Name+" has no sheet music lines");
            if(!asset.IsCorrectGuess(asset.title)) throw new Exception(room.Name+" rejects its own title");
            if(room.TableClue==null||room.WallClue==null||room.SideClue==null) throw new Exception(room.Name+" is missing a clue prop");
        }
        var boat=SongData.Load(SongData.RowBoatPath);
        foreach(string g in new[]{"Row, row, row your boat","row your boat"}) if(!boat.IsCorrectGuess(g)) throw new Exception("Rejected correct guess: "+g);
        if(boat.IsCorrectGuess("Michael row the boat ashore")) throw new Exception("Accepted wrong boat song");
        var tune=SongData.Load(SongData.TwinklePath);
        foreach(string g in new[]{"Twinkle, Twinkle, Little Star","twinkle twinkle","TWINKLE little star!","Ah! vous dirai-je, maman"})
            if(!tune.IsCorrectGuess(g)) throw new Exception("Rejected correct guess: "+g);
        foreach(string g in new[]{"","Alphabet song","Baa Baa Black Sheep","little star","twinkle"})
            if(tune.IsCorrectGuess(g)) throw new Exception("Accepted wrong guess: "+g);
        if(!tune.IsNearMiss("The Alphabet Song")) throw new Exception("Near miss not recognised");
        // A short blip must not set the key, and singing an octave lower still counts.
        var low=new SingingLock(tune,false);
        low.Hear(500,low.LeadIn+.01f);
        float at=low.LeadIn;
        for(int n=0;n<low.Target;n++) {
            float hz=98*Mathf.Pow(2,tune.notes[n]/12f);
            float[] wave=new float[1024];
            for(int i=0;i<wave.Length;i++) wave[i]=.3f*Mathf.Sin(i*2*Mathf.PI*hz/22050);
            float input=SingingLock.Detect(wave,22050);
            for(int j=1;j<=10;j++) low.Hear(input,at+j*.022f);
            at+=tune.Seconds(n); low.Advance(at+.001f);
        }
        if(low.Hits!=low.Target) throw new Exception("Low voice scored "+low.Hits+" of "+low.Target);
        foreach(bool full in new[]{false,true}) {
            var game=new SingingLock(tune,full);
            float time=game.LeadIn;
            for(int n=0;n<game.Target;n++) {
                float length=tune.Seconds(n);
                float hz=196*Mathf.Pow(2,tune.notes[n]/12f);
                float[] wave=new float[1024];
                for(int i=0;i<wave.Length;i++) wave[i]=.3f*Mathf.Sin(i*2*Mathf.PI*hz/22050);
                float input=n==1?0:n==3?900:SingingLock.Detect(wave,22050);
                for(int j=1;j<=10;j++) game.Hear(input,time+j*.022f);
                time+=length;
                game.Advance(time+.001f);
                if(game.Count!=n+1 || game.Matched[n]!=(n!=1 && n!=3)) throw new Exception("Timed scoring failed at "+n);
            }
            if(game.Hits!=game.Target-2 || game.Hits<game.Required) throw new Exception("Passing score failed");
            var silent=new SingingLock(tune,full);
            silent.Advance(100);
            if(silent.Count!=silent.Target || silent.Hits!=0) throw new Exception("Silent performance did not finish");
        }
        // "f u" is a two-letter answer: it must be the whole guess, so longer words that contain it don't count.
        var fu=SongData.Load("Songs/FU");
        foreach(string g in new[]{"f u","F U!","fu","f you","f u by mxrningstar"}) if(!fu.IsCorrectGuess(g)) throw new Exception("Rejected correct guess: "+g);
        foreach(string g in new[]{"","beautiful","full moon","funny song","Ode to Joyful"}) if(fu.IsCorrectGuess(g)) throw new Exception("Accepted wrong guess: "+g);
        if(!fu.IsNearMiss("mxrningstar")) throw new Exception("f u near miss not recognised");
        // Every room's whole song can be sung note for note at its own tempo.
        foreach(var room in RoomCatalog.Rooms) {
            var song=Resources.Load<SongData>(room.SongPath);
            var run=new SingingLock(song,true);
            float at2=run.LeadIn;
            for(int n=0;n<run.Target;n++) {
                float hz=196*Mathf.Pow(2,song.notes[n]/12f);
                float[] wave=new float[1024];
                for(int i=0;i<wave.Length;i++) wave[i]=.3f*Mathf.Sin(i*2*Mathf.PI*hz/22050);
                float input=SingingLock.Detect(wave,22050);
                for(int j=1;j<=10;j++) run.Hear(input,at2+j*.022f);
                at2+=song.Seconds(n); run.Advance(at2+.001f);
            }
            if(run.Hits!=run.Target) throw new Exception(room.Name+": a perfect singer scored "+run.Hits+" of "+run.Target);
        }
        string output=Environment.GetEnvironmentVariable("MUSIC_ROOM_BUILD") ?? "Builds/Windows/Singing Escape Room.exe";
        var report=BuildPipeline.BuildPlayer(EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),output,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
    }
}
