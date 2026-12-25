using System.Runtime.InteropServices;
using System.Text.Json;
using System.Diagnostics;
sealed class Shortcut:NativeWindow,IDisposable{
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    public bool Active{get;}
    readonly Action toggle;
    public Shortcut(Action toggle,Keys hotkey=Keys.G){
        this.toggle=toggle;
        CreateHandle(new CreateParams{Parent=new IntPtr(-3)});
        Active=RegisterHotKey(Handle,14,0x4003,(uint)hotkey);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&m.WParam.ToInt32()==14)toggle();
        base.WndProc(ref m);
    }
    public void Dispose(){if(Active)UnregisterHotKey(Handle,14);DestroyHandle();}
}
sealed partial class Options {
    public int Scene{get;set;}
    public bool Intro{get;set;}=true;
    public string Name{get;set;}="NovaTrack";
    public bool Rotate{get;set;}=true;
    public bool Shift{get;set;}=true;
    public bool Discord{get;set;}=true;

    static string FileName=>Path.Combine(AppContext.BaseDirectory,Environment.GetCommandLineArgs().Contains("--regression")?"regression.json":Environment.GetCommandLineArgs().Contains("--studio-test")?"studio-test.json":"settings.json");
    [System.Text.Json.Serialization.JsonIgnore] public bool SaveFailed{get;private set;}
    public static Options Load(){
        foreach(var path in new[]{FileName,FileName+".bak"}){
            if(!File.Exists(path))continue;
            try{
                var o=JsonSerializer.Deserialize<Options>(File.ReadAllBytes(path));
                o.Validate();return o;
            }catch{}
        }
        return new();
    }
    public void Save(){
        string tmp=FileName+".tmp";
        try{
            Validate();
            File.WriteAllBytes(tmp,JsonSerializer.SerializeToUtf8Bytes(this));
            if(File.Exists(FileName)){
                bool valid=false;
                try{JsonSerializer.Deserialize<Options>(File.ReadAllBytes(FileName)).Validate();valid=true;}catch{}
                if(valid)File.Replace(tmp,FileName,FileName+".bak");
                else File.Move(tmp,FileName,true);
            }else File.Move(tmp,FileName);
            SaveFailed=false;
        }catch{SaveFailed=true;}
    }
}
partial class Nova {
    Options settings=Options.Load();

    readonly EventWaitHandle openPanel=new(false,EventResetMode.AutoReset,@"Local\NovaTrackPanelEvent");
    Shortcut shortcut;
    Form panel;
    Readings readings=new(null,false,false);
    long nextSensor,introStart=-1,gpuUntil;
    bool suppressDiscord,sensing,discordManual,released,skipIntro,forceIntro;
    int[] previewPixels;
    string screenName="Connecting";
    async void Sensors(){
        sensing=true;
        try{var enabled=settings.Discord;var games=new Dictionary<string,int>(settings.Games,StringComparer.OrdinalIgnoreCase);
        var snapshot=settings.Games;
        var data=await Task.Run(()=>(MonitorData.Read(enabled),MonitorData.Sample(games)));
        if(snapshot!=settings.Games||closing)return;
        readings=data.Item1;if(gameName!=data.Item2.Item2)gameStart=Now;
        (stats,gameName,gameLayout)=data.Item2;}
        catch{readings=new(null,false,false);stats=new();gameName="";gameLayout=0;}
        finally{sensing=false;nextSensor=Now+2000;}
    }
    void ShowGpu(){
        trialEnd=offEnd=0;Rest(false);
        gpuUntil=Now<gpuUntil?0:Now+15000;
        skipIntro=true;forceIntro=false;nextSensor=0;sent=0;
    }
    void Replay(){trialEnd=offEnd=0;Rest(false);forceIntro=true;skipIntro=false;introStart=-1;gpuUntil=0;discordManual=false;sent=0;}
    async Task<bool> Extra(Song track){
        if(Resting){
            active=false;released=false;last=null;previous=null;previewPixels=null;
            screenName= "Default display  /  "+RestTime;
            return true;
        }
        bool manual=Now<gpuUntil;
        if(!settings.Intro&&!forceIntro)skipIntro=true;
        bool intro=!skipIntro&&(settings.Intro||forceIntro);
        if(!readings.Call)suppressDiscord=false;
        bool autoRelease=settings.Discord&&readings.Call&&readings.Bridge&&!suppressDiscord;
        if(!readings.Bridge)discordManual=false;
        if(!Testing&&Now>=offEnd&&!InGame&&!manual&&!intro&&(discordManual||autoRelease)&&Now>=demo){
            // Let the GameSense lease expire without blocking on stop_game.
            active=false;released=true;last=null;screenName="Discord  /  SteelSeries GG";previewPixels=null;
            return true;
        }
        if(released){released=false;previous=null;}
        bool gpu=manual;
        if(!intro&&!gpu)return await Modes(track);
        if(!bound||boundView!=0)await Bind(0);
        if(intro&&skipIntro)return await Modes(track);
        if(introStart<0&&intro){introStart=Now;bootId=settings.Shuffle?Random.Shared.Next(settings.Boot==null?9:10):settings.Scene;}
        long age=intro?Now-introStart:-1;
        if(age>=settings.Length){skipIntro=true;forceIntro=false;return await Modes(track);}
        if(!intro&&!Showing&&screenName=="GPU"&&active&&!Moving&&leaving==null&&Now-sent<750)return true;
        screenName=intro?"Startup":"GPU";
        var data=Oled.Heights.ToDictionary(h=>$"image-data-128x{h}",h=>intro?Oled.BootFrame(h,age,settings,bootId,readings.Gpu):Oled.Special(h,age,settings.Name,readings.Gpu,false,settings.Scene));
        await ShowFrame(data);last=null;previous=null;

        return true;
    }
    async Task ShowFrame(Dictionary<string,int[]> images){
        if(settings.Shift&&screenName!="Startup"){
            int[] shifts={0,1,1,0,-1,-1,0,1,-1};
            int phase=(int)(Now/60000%9);
            foreach(var key in images.Keys.ToArray())images[key]=Oled.Shift(images[key],shifts[phase],shifts[(phase+3)%9]);
        }
        if(Now<offEnd){previousScreen=leaving=null;displayed="";}else SmoothChange(images);
        if(Showing&&Now>=offEnd&&screenName!="Startup")foreach(int h in Oled.Heights)Oled.Pill(images[$"image-data-128x{h}"],h,notice,Now-noticeAt);
        previewPixels=images["image-data-128x64"];
        await Post("game_event",new{game,@event=evt,data=new{value=++counter%10000,frame=images}});
        sent=Now;active=true;
    }
}
