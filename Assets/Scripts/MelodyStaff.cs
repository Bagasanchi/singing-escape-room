using UnityEngine;

// Fixed-key sheet music keeps the shape of the tune familiar in every vocal range.
public sealed class MelodyStaff
{
    const int Lane = 478;
    static readonly Color Ink = new Color32(32,36,40,255), Paper = new Color32(255,253,247,255),
        Active = new Color32(174,81,14,255), Wash = new Color32(255,226,178,255),
        Done = new Color32(34,110,86,255);
    static readonly int[] Degree = {0,0,1,1,2,3,3,4,4,5,5,6,7};
    static readonly string[] LetterText = { "C", "D", "E", "F", "G", "A", "B", "C" };
    GUIStyle label;
    int page;
    float changed;
    // The texts change a few times a second at most, so they are rebuilt only when their numbers change.
    string header, levelText, scoreText;
    int headerKey = -1, levelKey = -1, scoreKey = -1;
    public void Reset() { page=0; changed=-1; }

    public void Draw(float w,float h,SingingLock song,float level=0)
    {
        if(label==null) label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
        var tune=song.Song; int current=song.Count, nextPage=tune.PhraseOf(Mathf.Min(current,song.Target-1));
        if(nextPage!=page) { page=nextPage; changed=Time.unscaledTime; }
        float slide=Mathf.SmoothStep(0,1,(Time.unscaledTime-changed)/.16f);
        GUI.BeginGroup(new Rect((w-570)/2,h-276,570,264));
        Fill(0,0,570,264,Ink); Fill(2,2,566,260,Paper);
        int key=page*4096+current*8;
        if(key!=headerKey) { headerKey=key; header="Phrase "+(page+1)+" / "+tune.PhraseCount(song.Target)+"     •     Note "+(current+1)+" / "+song.Target+"     •     Score in C"; }
        Text(18,6,534,22,header,14,Ink);
        for(int line=0;line<5;line++) Fill(20,50+9*line,530,1,Ink);
        Fill(20,50,1,37,Ink);
        // Bass clef curls around the F line, with one dot on either side. Drawn once into a picture, then reused.
        GUI.DrawTexture(new Rect(ClefLeft,ClefTop,ClefWidth,ClefHeight),Clef,ScaleMode.StretchToFill,true,0,Ink,0,0);
        GUI.BeginGroup(new Rect(72,29,Lane,102));
        if(page>0 && slide<1) DrawPhrase(page-1,-slide*Lane,song);
        DrawPhrase(page,page==0?0:(1-slide)*Lane,song);
        GUI.EndGroup();
        int target=Degree[song.Song.notes[Mathf.Min(current,song.Target-1)]];
        const int keyWidth=37,left=137,top=136;
        for(int k=0;k<8;k++) {
            int x=left+k*keyWidth;
            Fill(x,top,keyWidth+1,52,Ink); Fill(x+1,top+1,keyWidth-1,50,k==target?Wash:Color.white);
            Text(x,top+29,keyWidth,22,LetterText[k],14,k==target?Active:Ink,k==target);
            if(k==target) Fill(x+1,top+48,keyWidth-1,3,Active);
        }
        for(int k=0;k<7;k++) if(k!=2 && k!=6) Fill(left+(k+1)*keyWidth-10,top,20,29,Ink);
        // Microphone level, so a silent or muted mic is obvious straight away.
        Text(452,140,100,16,"Mic",12,Ink);
        Fill(462,158,80,10,Ink); Fill(463,159,78,8,Color.white);
        Fill(463,159,78*Mathf.Clamp01(level),8,level>.9f?Active:Done);
        int lk=(int)song.Level*2+(song.Keyed?1:0);
        if(lk!=levelKey) { levelKey=lk; levelText=song.Level+(song.Keyed?"":"   •   key not set"); }
        Text(452,170,100,16,levelText,11,Ink);
        Text(12,194,546,27,song.Guidance,17,Ink,true);
        Fill(80,225,410,3,new Color(.83f,.81f,.77f));
        Fill(80,225,410*song.Progress,3,Active);
        int sk=song.Hits*1024+song.Required;
        if(sk!=scoreKey) { scoreKey=sk; scoreText=song.Hits+" matched   •   "+song.Required+" to pass   •   Esc   Cancel"; }
        Text(8,231,554,22,scoreText,13,Ink);
        GUI.EndGroup();
    }
    void DrawPhrase(int index,float offset,SingingLock song)
    {
        int current=song.Count, first=song.Song.PhraseStart(index), phrase=Mathf.Min(song.Song.PhraseStart(index+1),song.Target)-first;
        for(int i=0;i<phrase;i++) {
            int n=first+i;
            int degree=Degree[song.Song.notes[n]];
            float x=offset+(i+.5f)*Lane/phrase;
            // Bottom line is G2. C3 sits three diatonic steps above it.
            float y=57-(3+degree)*4.5f;
            Color color=n==current?Active:n<current?(song.Matched[n]?Done:new Color(.66f,.23f,.24f)):Ink;
            bool down=degree>=1;
            Fill(x+(down?-8:6),down?y:y-28,2,28,color);
            Oval(x,y,17,10,color);
            if(song.Song.Beats(n)>=2) Oval(x,y,9,4,Paper);
            Text(x-20,72,40,23,LetterText[degree],19,color,true);
            if(n==current) Fill(x-13,95,26,3,Active);
            if(n<current) Text(x+10,70,17,16,song.Matched[n]?"✓":"×",12,color);
        }
    }
    static void Fill(float x,float y,float w,float h,Color c) {
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,0);
    }
    // One soft-edged disc picture, stretched into every note head (it used to be up to 17 thin strips each).
    static Texture2D disc, clef;
    static Texture2D Disc {
        get {
            if(disc) return disc;
            const int n=64; disc=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Note head",wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                float dx=(x+.5f)/n*2-1, dy=(y+.5f)/n*2-1, edge=(1-Mathf.Sqrt(dx*dx+dy*dy))*n/2;
                px[y*n+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01(edge+.5f)*255));
            }
            disc.SetPixels32(px); disc.Apply(false,true);
            return disc;
        }
    }
    static void Oval(float x,float y,float w,float h,Color c) {
        GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),Disc,ScaleMode.StretchToFill,true,0,c,0,0);
    }

    // The bass clef, painted once at 4x size from the same curves and dots as before.
    const float ClefLeft=28,ClefTop=42,ClefWidth=32,ClefHeight=42;
    static Texture2D Clef {
        get {
            if(clef) return clef;
            const int scale=4; int w=(int)ClefWidth*scale, h=(int)ClefHeight*scale;
            var a=new float[w*h];
            void Rect(float x,float y,float rw,float rh) {
                for(int py=(int)((y-ClefTop)*scale);py<(int)((y+rh-ClefTop)*scale);py++)
                for(int px=(int)((x-ClefLeft)*scale);px<(int)((x+rw-ClefLeft)*scale);px++)
                    if(px>=0&&py>=0&&px<w&&py<h) a[py*w+px]=1;
            }
            void Dot(float cx,float cy,float d) {
                for(int py=0;py<h;py++) for(int px=0;px<w;px++) {
                    float x=ClefLeft+(px+.5f)/scale-cx, y=ClefTop+(py+.5f)/scale-cy;
                    if(x*x+y*y<=d*d/4) a[py*w+px]=1;
                }
            }
            void Curve(Vector2 p0,Vector2 p1,Vector2 p2,Vector2 p3) {
                for(int i=0;i<=112;i++) { float t=i/112f,u=1-t; var pt=u*u*u*p0+3*u*u*t*p1+3*u*t*t*p2+t*t*t*p3; Rect(pt.x,pt.y,2.5f,2); }
            }
            Dot(34,59,8);
            Curve(new Vector2(32,59),new Vector2(31,46),new Vector2(54,45),new Vector2(50,61));
            Curve(new Vector2(50,61),new Vector2(49,71),new Vector2(39,79),new Vector2(31,81));
            Dot(56,54.5f,3); Dot(56,63.5f,3);
            clef=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Bass clef",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[w*h];
            // GUI pictures are drawn top row last, so flip while copying.
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) px[(h-1-y)*w+x]=new Color32(255,255,255,(byte)(a[y*w+x]*255));
            clef.SetPixels32(px); clef.Apply(false,true);
            return clef;
        }
    }
    void Text(float x,float y,float w,float h,string value,int size,Color color,bool bold=false) {
        label.fontSize=size; label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.normal.textColor=color; GUI.Label(new Rect(x,y,w,h),value,label);
    }
}
