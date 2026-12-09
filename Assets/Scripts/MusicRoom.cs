using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class MusicRoom : MonoBehaviour
{
    SongData tune;
    Difficulty difficulty;
    float level;
    readonly GameObject[] seals = new GameObject[3];
    readonly bool[] found = new bool[3];
    Renderer[][] sealParts;
    RoomAudio sound;
    // The run's pressure: a countdown that hints and wrong guesses eat into.
    public const float TimeLimit = 300, HintCost = 30, WrongGuessCost = 15;
    float timeLeft = TimeLimit;
    int hintsUsed, looked = -1;
    bool lost;
    GameObject door;
    Camera eye;
    FirstPersonPlayer walker;
    AudioSource speaker;
    AudioClip mic;
    string device, message = "", prompt = "";
    float messageUntil, nextSample, started, performanceStart;
    int cluesFound, lastPosition;
    bool full, open, encore, escaped, preview, guessed, guessing;
    string guess = "";
    int guessFrame, wrongGuesses;
    readonly MelodyStaff staff = new MelodyStaff();
    SingingLock song;
    float[] raw, mono;
    AudioClip example;

    void Start()
    {
        tune=SongData.Load();
        difficulty=(Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("difficulty",(int)Difficulty.Normal),0,2);
        walker=GetComponent<FirstPersonPlayer>(); eye=walker.playerCamera.GetComponent<Camera>();
        speaker=gameObject.AddComponent<AudioSource>();
        sound=gameObject.AddComponent<RoomAudio>();
        RoomProps.Init(GameObject.Find("Table_Top").GetComponent<Renderer>().sharedMaterial);
        var teal=new Color(.10f,.25f,.28f);
        foreach (string name in new[]{"Wall_Left","Wall_Right","Wall_Front"}) Paint(GameObject.Find(name),teal);
        Paint(GameObject.Find("Floor"),new Color(.42f,.31f,.23f));
        Paint(GameObject.Find("Table_Top"),new Color(.49f,.26f,.11f));
        Paint(GameObject.Find("Table_Leg"),new Color(.28f,.15f,.08f));
        GameObject.Find("Wall_Back").SetActive(false);
        RoomProps.Box("Left jamb",new Vector3(-1.8f,1.5f,3.1f),new Vector3(4.4f,3,.2f),teal);
        RoomProps.Box("Right jamb",new Vector3(2.9f,1.5f,3.1f),new Vector3(2.2f,3,.2f),teal);
        RoomProps.Box("Lintel",new Vector3(1.1f,2.65f,3.1f),new Vector3(1.4f,.7f,.2f),teal);
        door=RoomProps.Box("Singing door",new Vector3(1.1f,1.15f,3.1f),new Vector3(1.4f,2.3f,.18f),new Color(.55f,.32f,.12f));
        RoomProps.Box("Threshold",new Vector3(1.1f,-.1f,4.4f),new Vector3(2.5f,.2f,3),teal);
        RoomProps.Box("Ceiling",new Vector3(0,3.1f,0),new Vector3(8.4f,.2f,6.4f),teal);
        var lamp=new GameObject("Reading light").AddComponent<Light>();
        lamp.type=LightType.Point; lamp.transform.position=new Vector3(0,2.7f,0); lamp.range=10; lamp.intensity=5; lamp.color=new Color(1,.88f,.72f);
        var placeholder=GameObject.Find("Hint");
        seals[0]=RoomProps.Star(new Vector3(placeholder.transform.position.x,.75f,placeholder.transform.position.z));
        placeholder.SetActive(false);
        seals[1]=RoomProps.StarChart(new Vector3(-3.97f,1.45f,-1.7f));
        seals[2]=RoomProps.MusicBox(new Vector3(2.9f,0,-2.4f));
        RoomProps.Decor();
        sealParts=new Renderer[seals.Length][];
        for(int i=0;i<seals.Length;i++)
            sealParts[i]=System.Array.FindAll(seals[i].GetComponentsInChildren<Renderer>(),r=>r.name==RoomProps.BrassPart);
    }
    // Clues glow softly until read, and brighten when you look at them.
    void ShineClues()
    {
        for(int i=0;i<seals.Length;i++) {
            float glow=found[i]?.8f:i==looked?1.35f:1+.12f*Mathf.Sin(Time.time*3+i);
            foreach(var part in sealParts[i]) part.material.color=RoomProps.Brass*glow;
        }
    }
    int SealAt(Transform hit)
    {
        for(int i=0;i<seals.Length;i++) if(hit.IsChildOf(seals[i].transform)) return i;
        return -1;
    }
    void Tick()
    {
        // The clock runs while you explore, stops while you sing, and stops for good once the door opens.
        if(open||song!=null) return;
        float before=timeLeft;
        timeLeft-=Time.deltaTime;
        if(timeLeft<=30 && Mathf.Ceil(timeLeft)<Mathf.Ceil(before)) sound.Tick();
        if(timeLeft<=0) { timeLeft=0; Lose(); }
    }
    void Lose()
    {
        lost=true; StopListening(); speaker.Stop(); StopAllCoroutines(); preview=false;
        guessing=false; walker.enabled=false; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        sound.Lose();
    }
    void Spend(float seconds) { timeLeft=Mathf.Max(1,timeLeft-seconds); }
    void GiveHint()
    {
        var hints=tune.extraHints;
        if(hints==null||hints.Length==0) { Say("No more hints in this room."); return; }
        if(hintsUsed<hints.Length) { Spend(HintCost); hintsUsed++; sound.Click(); }
        Say("Hint "+hintsUsed+"/"+hints.Length+":  "+hints[Mathf.Max(0,hintsUsed-1)]);
    }
    static string Clock(float seconds) { int s=Mathf.CeilToInt(seconds); return s/60+":"+(s%60).ToString("00"); }
    static void Paint(GameObject obj,Color color) { obj.GetComponent<Renderer>().material.color=color; }
    void Say(string text) { message=text; messageUntil=Time.unscaledTime+7; }
    void Update()
    {
        var keys=Keyboard.current; if(keys==null)return;
        if(escaped||lost) { if(keys.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
        ShineClues();
        Tick();
        if(lost) return;
        if(open) {
            var pos=door.transform.position; pos.y=Mathf.MoveTowards(pos.y,3.55f,Time.deltaTime*2); door.transform.position=pos;
            if(transform.position.z>3.35f) { StopListening(); speaker.Stop(); escaped=true; walker.enabled=false; Cursor.lockState=CursorLockMode.None; Cursor.visible=true; sound.Win(); return; }
        }
        prompt="";
        // Stand still while singing or typing, so the performance has your full attention.
        walker.enabled=song==null && !guessing;
        if(preview||guessing)return;
        if(song!=null) {
            if(keys.escapeKey.wasPressedThisFrame) StopListening();
            else {
                song.Advance(Time.unscaledTime-performanceStart);
                if(song.Count==song.Target) FinishPerformance();
                else Sample();
            }
            return;
        }
        if(!open && keys.hKey.wasPressedThisFrame) GiveHint();
        looked=-1;
        if(Physics.Raycast(eye.transform.position,eye.transform.forward,out var hit,2.6f)) {
            int index=SealAt(hit.transform);
            looked=index;
            if(index>=0) {
                prompt="E   Read clue";
                if(keys.eKey.wasPressedThisFrame) {
                    if(!found[index]) { found[index]=true; cluesFound++; }
                    sound.Clue();
                    Say(tune.Clue(index));
                    if(index==2 && tune.teaserNotes>0) StartCoroutine(Preview(Mathf.Min(tune.teaserNotes,tune.NoteCount)));
                }
            }
        }
        bool atDoor=!encore && Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(1.1f,3))<2.5f;
        if(atDoor && !guessed) {
            prompt="E   Name the song";
            if(keys.eKey.wasPressedThisFrame) OpenGuess();
        }
        else if(atDoor) {
            if(open)full=true;
            prompt="E   Sing     P   Hear melody"+(open?"":"     Tab   Change length")
                +"\nM   Mic: "+MicLabel()+"     Q   Difficulty: "+difficulty;
            if(!open && keys.tabKey.wasPressedThisFrame) full=!full;
            if(keys.mKey.wasPressedThisFrame) NextMic();
            if(keys.qKey.wasPressedThisFrame) { difficulty=(Difficulty)(((int)difficulty+1)%3); PlayerPrefs.SetInt("difficulty",(int)difficulty); }
            if(keys.pKey.wasPressedThisFrame)StartCoroutine(Preview(full?tune.NoteCount:tune.shortVersionNotes));
            else if(keys.eKey.wasPressedThisFrame)Begin();
        }
    }
    void OpenGuess()
    {
        guessing=true; guess=""; guessFrame=Time.frameCount;
        walker.enabled=false; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
    }
    void CloseGuess()
    {
        guessing=false; walker.enabled=true; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
    }
    void SubmitGuess()
    {
        if(SongData.Letters(guess).Length==0) return;
        if(tune.IsCorrectGuess(guess)) {
            guessed=true; CloseGuess(); sound.Right();
            Say("The brass plate glows. The door is listening now: press E to sing it.");
            return;
        }
        wrongGuesses++; Spend(WrongGuessCost); sound.Wrong();
        Say(tune.IsNearMiss(guess)
            ? tune.nearMissReply
            : "The plate stays dark. "+(cluesFound<3?"Maybe another clue would help.":"Read the clues again, or press H for a hint."));
        guess="";
    }
    IEnumerator Preview(int count)
    {
        preview=true;
        int rate=22050, total=0;
        for(int n=0;n<count;n++) total+=Mathf.RoundToInt(rate*tune.Seconds(n));
        var data=new float[total]; int start=0;
        for(int n=0;n<count;n++) {
            int length=Mathf.RoundToInt(rate*tune.Seconds(n));
            float hz=261.63f*Mathf.Pow(2,tune.notes[n]/12f);
            for(int i=0;i<length*.88f;i++) data[start+i]=.18f*Mathf.Sin(2*Mathf.PI*hz*i/rate)*Mathf.Min(1,i/100f)*Mathf.Exp(-3f*i/length);
            start+=length;
        }
        example=AudioClip.Create("Melody",data.Length,1,rate,false); example.SetData(data,0);
        speaker.clip=example; speaker.Play();
        while(speaker.isPlaying) { if(Keyboard.current.escapeKey.wasPressedThisFrame)speaker.Stop(); yield return null; }
        speaker.clip=null; Destroy(example);

        preview=false;
    }
    void Begin()
    {
        try {
            if(Microphone.devices.Length==0) { Say("No microphone found. Connect one and press E again."); return; }
            device=ChosenMic(); mic=Microphone.Start(device,true,2,22050);
            if(!mic) { Say("Microphone unavailable. Check microphone access and retry."); return; }
            mono=new float[Mathf.NextPowerOfTwo(mic.frequency/32)]; raw=new float[mono.Length*mic.channels];
            sound.Duck(true); staff.Reset(); level=0; song=new SingingLock(tune,full,difficulty); performanceStart=started=Time.unscaledTime; lastPosition=-1;
        } catch(System.Exception) { StopListening(); Say("Microphone unavailable. Check input permissions and retry."); }
    }
    void Sample()
    {
        float now=Time.unscaledTime;
        if(now<nextSample)return; nextSample=now+.02f;
        int pos=Microphone.GetPosition(device);
        if(pos<=0 || pos==lastPosition) {
            if(now-started>3) { StopListening(); Say("No microphone signal. Check the input device and retry."); } return;
        }
        if(lastPosition<0 && pos<mono.Length)return;
        lastPosition=pos; started=now;
        if(!mic.GetData(raw,(pos-mono.Length+mic.samples)%mic.samples)) { StopListening(); Say("Could not read microphone. Try again."); return; }
        double sum=0;
        for(int i=0;i<mono.Length;i++) { mono[i]=raw[i*mic.channels]; sum+=mono[i]*mono[i]; }
        // Show loudness on a decibel scale: -60 dB reads empty, 0 dB full.
        float db=10*Mathf.Log10((float)(sum/mono.Length)+1e-10f);
        level=Mathf.Max(Mathf.Clamp01((db+60)/60),level*.85f);
        song.Hear(SingingLock.Detect(mono,mic.frequency),now-performanceStart);
    }
    void FinishPerformance() {
        string score=song.Hits+" / "+song.Target+" notes";
        bool passed=song.Hits>=song.Required;
        int needed=song.Required;
        StopListening();
        if (!passed) { sound.Wrong(); Say(score+". Match "+needed+" to pass. Press E at the door to retry."); return; }
        if(!open) sound.Door(); else sound.Right();
        open=true; encore=full;
        Say(score+(encore?"   Golden Star earned!":"   Door unlocked!")+" Walk through the doorway.");
    }
    string ChosenMic()
    {
        string saved=PlayerPrefs.GetString("microphone","");
        return System.Array.IndexOf(Microphone.devices,saved)>=0 ? saved : Microphone.devices[0];
    }
    void NextMic()
    {
        var all=Microphone.devices; if(all.Length==0) return;
        int i=(System.Array.IndexOf(all,ChosenMic())+1)%all.Length;
        PlayerPrefs.SetString("microphone",all[i]);
    }
    string MicLabel()
    {
        if(Microphone.devices.Length==0) return "none found";
        string name=ChosenMic();
        return (name.Length>26?name.Substring(0,25)+"…":name)+(Microphone.devices.Length>1?"":" (only one)");
    }
    void StopListening() { if(mic) { Microphone.End(device); Destroy(mic); } mic=null; song=null; if(sound) sound.Duck(false); }
    void OnDisable() { StopListening(); }
    void OnGUI()
    {
        float scale=Mathf.Min(Screen.width/800f,Screen.height/480f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(escaped) {
            GUI.Box(new Rect(w/2-200,h/2-80,400,160),"ROOM CLEARED\n\n"+(encore?"Golden Star  •  Full verse":"Silver Star  •  Opening phrase")
                +"\n\nTime left  "+Clock(timeLeft)+"     Hints  "+hintsUsed+"     Wrong guesses  "+wrongGuesses
                +"\nDifficulty  "+difficulty+"\n\nR   Play again");
            return;
        }
        if(lost) {
            GUI.Box(new Rect(w/2-200,h/2-70,400,140),"OUT OF TIME\n\nThe candles gutter and the door stays shut.\n"
                +(guessed?"You knew the song. Sing it a little sooner next time.":cluesFound<3?"Clues found  "+cluesFound+"/3":"The clues were all there.")
                +"\n\nR   Try again");
            return;
        }
        string goal=open?"Exit through the singing door":guessed?"Sing at the door   •   "+(full?"Full verse":"Opening phrase"):cluesFound<3?"Find the three brass objects":"Name the song at the door";
        GUI.Box(new Rect(14,14,330,82),"THE MUSIC ROOM    •    "+cluesFound+"/3 clues\n"+goal
            +"\nTime  "+Clock(timeLeft)+(open?"":"      H   Hint (-"+HintCost+"s)")+"\nWASD   Walk      Mouse   Look      "+difficulty);
        if(timeLeft<=60 && !open) {
            var style=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            style.normal.textColor=Color.Lerp(new Color(1,.3f,.25f),Color.white,Mathf.PingPong(Time.time*2,1)*(timeLeft<=30?1:.3f));
            GUI.Label(new Rect(w/2-60,12,120,32),Clock(timeLeft),style);
        }
        if(guessing) { DrawGuess(w,h); if(Time.unscaledTime<messageUntil)GUI.Box(new Rect(w/2-315,h-132,630,50),message); return; }
        GUI.Label(new Rect(w/2-3,h/2-10,18,20),"+");
        if(song!=null) {
            staff.Draw(w,h,song,level);
            return;
        }
        string text=
            preview?"Listen to the melody    •    Esc   Stop":prompt;
        if(text.Length>0)GUI.Box(new Rect(w/2-255,h-72,510,52),text);
        if(song==null && Time.unscaledTime<messageUntil)GUI.Box(new Rect(w/2-315,h-132,630,50),message);
    }
    void DrawGuess(float w,float h)
    {
        var e=Event.current;
        if(e.type==EventType.KeyDown) {
            if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter) { SubmitGuess(); e.Use(); return; }
            if(e.keyCode==KeyCode.Escape) { CloseGuess(); e.Use(); return; }
        }
        GUI.Box(new Rect(w/2-220,h/2-80,440,150),"The door has no handle, only a brass plate:\n\nNAME THE SONG, THEN SING IT"+(wrongGuesses>0?"\n\nWrong guesses: "+wrongGuesses:""));
        // Skip the frame the panel opened so the E press doesn't land in the box.
        if(Time.frameCount>guessFrame) {
            GUI.SetNextControlName("Guess");
            guess=GUI.TextField(new Rect(w/2-180,h/2+12,360,26),guess,40);
            GUI.FocusControl("Guess");
        }
        GUI.Label(new Rect(w/2-180,h/2+44,360,20),"Enter   Guess        Esc   Back");
    }
}
