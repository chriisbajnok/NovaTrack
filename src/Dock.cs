using System.Runtime.InteropServices;
using System.Text.Json;
using System.Diagnostics;
sealed class Shortcut:NativeWindow,IDisposable{
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    public bool Active{get;}
    readonly Action toggle;
    public Shortcut(Action toggle){
        this.toggle=toggle;
        CreateHandle(new CreateParams{Parent=new IntPtr(-3)});
        Active=RegisterHotKey(Handle,14,0x4003,(uint)Keys.G);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&m.WParam.ToInt32()==14)toggle();
        base.WndProc(ref m);
    }
    public void Dispose(){if(Active)UnregisterHotKey(Handle,14);DestroyHandle();}
}
sealed class Options {
    public bool Intro{get;set;}=true;
    public string Name{get;set;}="NovaTrack";
    public bool Rotate{get;set;}=true;
    public bool Shift{get;set;}=true;
    public bool Discord{get;set;}=true;
    public bool Wheel{get;set;}
    static string FileName=>Path.Combine(AppContext.BaseDirectory,"settings.json");
    public static Options Load(){
        try{return JsonSerializer.Deserialize<Options>(File.ReadAllText(FileName))??new();}catch{return new();}
    }
    public void Save(){try{File.WriteAllText(FileName,JsonSerializer.Serialize(this));}catch{}}
}
partial class Nova {
    readonly Options settings=Options.Load();
    readonly Dial dial=new();
    readonly EventWaitHandle openPanel=new(false,EventResetMode.AutoReset,@"Local\NovaTrackPanelEvent");
    Shortcut shortcut;
    Form panel;
    Readings readings=new(null,false,false);
    long nextSensor,introStart=-1,gpuUntil;
    bool suppressDiscord,sensing,discordManual,released,skipIntro,forceIntro;
    int[] previewPixels;
    string screenName="Kapcsolódás";
    async void Sensors(){
        sensing=true;
        try{var enabled=settings.Discord;readings=await Task.Run(()=>MonitorData.Read(enabled));}
        catch{readings=new(null,false,false);}
        finally{sensing=false;nextSensor=Now+2000;}
    }
    void ShowGpu(){
        gpuUntil=Now<gpuUntil?0:Now+15000;
        skipIntro=true;nextSensor=0;sent=0;
    }
    void Replay(){forceIntro=true;skipIntro=false;introStart=-1;gpuUntil=0;discordManual=false;sent=0;}
    async Task<bool> Extra(Song track){
        bool manual=Now<gpuUntil;
        if(!settings.Intro&&!forceIntro)skipIntro=true;
        bool intro=!skipIntro&&(settings.Intro||forceIntro);
        if(!readings.Call)suppressDiscord=false;
        bool autoRelease=settings.Discord&&readings.Call&&readings.Bridge&&!suppressDiscord;
        if(!readings.Bridge)discordManual=false;
        if(!manual&&!intro&&(discordManual||autoRelease)&&Now>=demo){
            // Let the GameSense lease expire without blocking on stop_game.
            active=false;released=true;last=null;screenName="Discord  /  SteelSeries GG";previewPixels=null;
            return true;
        }
        if(released){released=false;previous=null;}
        bool gpu=manual||(track==null&&clockOn&&settings.Rotate&&view==0&&Now%20000>=13000);
        if(!intro&&!gpu)return false;
        if(!bound||boundView!=0)await Bind(0);
        if(introStart<0&&intro)introStart=Now;
        long age=intro?Now-introStart:-1;
        if(age>=Oled.IntroMs){skipIntro=true;forceIntro=false;return false;}
        if(!intro&&screenName=="GPU"&&active&&Now-sent<750)return true;
        screenName=intro?"Indítás":"GPU";
        var data=Oled.Heights.ToDictionary(h=>$"image-data-128x{h}",h=>Oled.Special(h,age,settings.Name,readings.Gpu));
        await ShowFrame(data);last=null;previous=null;

        return true;
    }
    async Task ShowFrame(Dictionary<string,int[]> images){
        if(settings.Shift&&screenName!="Indítás"){
            int[] shifts={0,1,1,0,-1,-1,0,1,-1};
            int phase=(int)(Now/60000%9);
            foreach(var key in images.Keys.ToArray())images[key]=Oled.Shift(images[key],shifts[phase],shifts[(phase+3)%9]);
        }
        previewPixels=images["image-data-128x64"];
        await Post("game_event",new{game,@event=evt,data=new{value=++counter%10000,frame=images}});
        sent=Now;active=true;
    }
}
