using System.Net.Http.Json;
using System.Text.Json;
using System.Globalization;
using System.Text.RegularExpressions;
using Windows.Media.Control;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

partial class Nova : ApplicationContext {
    const string game="NOVATRACK", evt="TRACK";
    readonly HttpClient http=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(12)};
    readonly NotifyIcon tray=new(){Icon=Identity.TrayIcon,Text="NovaTrack"};
    readonly ToolStripMenuItem status=new("Starting…"){Enabled=false};
    readonly System.Windows.Forms.Timer timer=new(){Interval=90};
    Manager manager;
    record Song(string Title,string Artist);
    Song song, last;
    string url;
    bool bound,active,busy,closing;
    long demo,nextRead,start,sent,retry;
    int counter;
    static readonly string setting=PrefPath("view.txt");
    static string ReadPref(string path){try{return File.ReadAllText(path);}catch{return "";}}
    int view=int.TryParse(ReadPref(setting),out var id)&&id>=0&&id<=2?id:0;
    int boundView=-1;
    bool remaining;
    double position,duration,speed;
    long anchor;
    string timeText="";
    static string Clock(double seconds){
        var n=(long)Math.Clamp(seconds,0,359999);
        return n>=3600?$"{n/3600}:{n/60%60:00}:{n%60:00}":$"{n/60}:{n%60:00}";
    }
    void Timeline(Session s,bool idle){
        position=duration=speed=0;
        anchor=Now;
        try{
            var t=s.GetTimelineProperties();
            var length=t.EndTime.TotalSeconds-t.StartTime.TotalSeconds;
            if(length<=0||length>359999)return;
            duration=length;
            double rate=s.GetPlaybackInfo().PlaybackRate??1;
            speed=idle?0:double.IsFinite(rate)?Math.Clamp(rate,0,16):1;
            double age=(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds;
            position=t.Position.TotalSeconds-t.StartTime.TotalSeconds+(age>0&&age<86400?age*speed:0);
        }catch{}
    }
    static long Now=>Environment.TickCount64;
    static string Clean(string s)=>Regex.Replace(s??"",@"\s+"," ").Trim().Normalize();
    readonly TrackTransition transition=new();
    bool holding;
    bool HoldTrack(){
        holding=transition.Hold(song!=null&&!paused,Now);
        if(holding && speed!=0){position+=(Now-anchor)*speed/1000d;speed=0;}
        return holding;
    }
    async Task<Song> Read(){
        holding=false;
        manager??=await Manager.RequestAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3));
        var current=manager.GetCurrentSession();
        var sessions=manager.GetSessions();
        var all=new[]{current}.Concat(sessions).Where(x=>x!=null).Distinct().ToList();
        var candidates=all.Concat(all.OrderByDescending(x=>x==target)).ToArray();
        for(int i=0;i<candidates.Length;i++){
            var s=candidates[i];
            bool idle=i>=all.Count;
            if(s==null) continue;
            try {
                var state=s.GetPlaybackInfo()?.PlaybackStatus;
                if(idle?state!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused:state!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)continue;
                var m=await s.TryGetMediaPropertiesAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
                var t=Clean(m.Title);
                if(t=="")continue;
                var a=Clean(m.Artist);
                if(a=="")a=Clean(m.AlbumArtist);
                a=Regex.Replace(a,@" - Topic$","");
                if(a==""){
                    var parts=Regex.Split(t,@"\s+[-–—]\s+",RegexOptions.None);
                    if(parts.Length==2){a=parts[0];t=parts[1];}
                    else a=Clean(m.AlbumTitle);
                }
                if(idle&&HoldTrack())return song;
                if(!idle)transition.Playing();
                if(idle&&!paused)pauseUntil=Now+12000;
                target=s;paused=idle;
                source=Detect(s.SourceAppUserModelId,m.AlbumTitle,m.Subtitle);
                if(showCover&&settings.Player==0&&view==0)await Artwork(string.Join("\n",s.SourceAppUserModelId,t,a,m.AlbumTitle),m.Thumbnail);
                Timeline(s,idle);
                return new(t,a==""?"Playback":a);
            } catch {}
        }
        if(HoldTrack())return song;
        target=null;paused=false;position=duration=speed=0;timeText="";return null;
    }
    async Task Post(string endpoint,object payload){
        using var r=await http.PostAsJsonAsync(url+endpoint,payload);
        r.EnsureSuccessStatusCode();
    }
    async Task Bind(int? temporary=null){
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"SteelSeries","SteelSeries Engine 3","coreProps.json");
        using var doc=JsonDocument.Parse(File.ReadAllText(path));
        var addr=doc.RootElement.GetProperty("address").GetString();
        if(!Regex.IsMatch(addr,@"^127\.0\.0\.1:[0-9]+$"))throw new IOException();
        url="http://"+addr+"/";
        await Post("game_metadata",new{game,game_display_name="NovaTrack",developer="NovaTrack",deinitialize_timer_length_ms=2200});
        object Line(string key,bool bold)=>new Dictionary<string,object>{{"has-text",true},{"context-frame-key",key},{"bold",bold}};
        object bar=new Dictionary<string,object>{{"has-text",false},{"has-progress-bar",true},{"context-frame-key","progress"}};
        var rows=new List<object>{Line("title",true),Line("time",false)};
        int selected=temporary??view; if(selected!=2)rows.Add(bar);
        var handler=new Dictionary<string,object>{{"device-type","screened"},{"zone","one"},{"mode","screen"},{"datas",new[]{new{lines=rows.ToArray()}}}};
        await Post("bind_game_event",new{game,@event=evt,min_value=0,max_value=9999,icon_id=0,handlers=selected==0?Oled.Heights.Select(Oled.Handler).ToArray():new object[]{handler}});
        boundView=selected;bound=true;previous=null;
    }
    static string Scroll(string s,int width,long elapsed){
        var indices=StringInfo.ParseCombiningCharacters(s);
        if(indices.Length<=width)return s;
        int n=(int)Math.Clamp((elapsed/240)%(indices.Length-width+15)-7,0,indices.Length-width);
        return s[indices[n]..(n+width==indices.Length?s.Length:indices[n+width])];
    }
    async Task Send(Song track){
        if(await Extra(track))return;
        if(!bound||boundView!=view)await Bind();

        if(track==null&&boundView==0&&clockOn){
            if(last==idleScreen&&active&&leaving==null&&Now-sent<800)return;
            track=idleScreen;
        }
        if(track==null){
            
            active=false;last=null;screenName="Default display";previewPixels=null;return;
        }
        if(last!=track){start=Now;last=track;}
        var label=track.Artist=="Playback"?track.Title:track.Title+"  -  "+track.Artist;
        var title=Scroll(label,16,Now-start);
        double total=track==sample?225:duration;
        double pos=Math.Clamp(track==sample?82+(Now-start)/1000d:position+(Now-anchor)*speed/1000d,0,total);
        int progress=total>0?(int)(100*pos/total):0;
        var time=total>0?(remaining?"-"+Clock(Math.Ceiling(total-pos)):Clock(pos))+" / "+Clock(total):"Playback";
        if(total>=3600)time=time.Replace(" ","");
        timeText=time;
        
        var frame=new Song(title,time+":"+progress);
        if(boundView!=0 && active && frame==previous && Now-sent<850)return;
        object payload=new{title,time,progress};
        if(boundView==0){
            string left=remaining?"-"+Clock(Math.Ceiling(total-pos)):Clock(pos);
            string right=total>0?Clock(total):"";
            long elapsed=Now-start;
            var display=BuildDisplay(track);
            screenName=track==idleScreen?"Clock":paused&&track!=sample?"Paused":"Player";
            var images=Oled.Heights.ToDictionary(h=>$"image-data-128x{h}",h=>Oled.Render(h,track.Title,track.Artist,left,right,total>0?pos/total:0,elapsed,paused:paused&&track!=sample,cover:track!=sample?Art(h):null,display:display));
            await ShowFrame(images);previous=frame;return;
        }
        previewPixels=null;screenName="Text view";
        await Post("game_event",new{game,@event=evt,data=new{value=++counter%10000,frame=payload}});
        previous=frame;sent=Now;active=true;
    }
    Song previous;
    static readonly Song sample=new("NovaTrack","OLED test");
    void State(string s){
        status.Text=s.Replace("&","&&");
        tray.Text="NovaTrack • "+BatterySummary+" • "+(s.Length>46?s[..46]+"…":s);
    }
    void PlaybackNotice(Song old,bool wasPaused){
        if(old==null||old!=song||holding||wasPaused==paused)return;
        Notify(paused?Alert.Pause:Alert.Resume,paused?T("Szünet","Paused"):T("Lejátszás","Playing"));
    }
    async void Tick(object sender,EventArgs args){
        if(closing)return;
        Pulse();PollCharge();ChargeWarning();if(openPanel.WaitOne(0))OpenPanel();

        if(!sensing&&Now>=nextSensor)Sensors();
        if(busy)return;
        busy=true;
        try{
            if(Now>=nextRead){
                try{var old=song;var was=paused;song=await Read();PlaybackNotice(old,was);}catch{manager=null;if(!HoldTrack()){song=null;target=null;paused=false;}}
                nextRead=Now+(holding?150:450);
            }
            RefreshButtons();
            if(Now<retry)return;
            var track=Now<demo?sample:paused&&Now>=pauseUntil?null:song;
            await Send(track);
            timer.Interval=Moving||screenName=="Startup"?48:90;
            State(song==null?T("Lejátszásra vár","Waiting for playback"):(paused?T("Szünet • ","Paused • "):"")+Scroll(song.Title,44,0)+"  /  "+Scroll(song.Artist,32,0)+(track==song?"   "+timeText:""));
        }catch(Exception ex){
            bound=false;active=false;retry=Now+3000;
            screenName=ex is HttpRequestException or IOException or TaskCanceledException or JsonException?
                T("GG nem elérhető","GG offline"):T("Kijelzőhiba","Display error");
            State(screenName+T(" • újrapróbálkozás"," • retrying"));
        }
        finally{busy=false;}
    }
    async void Quit(object sender,EventArgs e){
        closing=true;timer.Stop();
        while(busy)await Task.Delay(50);

        foreach(var w in watches)try{w.Stop();}catch{}shortcut?.Dispose();openPanel.Dispose();panel?.Dispose();ClearArt();tray.Dispose();chargeIcon?.Dispose();ExitThread();
    }
    ToolStripMenuItem clockItem,remainingItem,artItem;
    Nova(){
        var menu=new ContextMenuStrip();
        AddControls(menu);AddOptions(menu);
        var art=artItem=new ToolStripMenuItem("Show cover art"){Checked=showCover,CheckOnClick=true};
        art.CheckedChanged+=(_,_)=>{
            showCover=art.Checked;nextRead=nextCover=0;if(!showCover)ClearArt();
            try{
                var file=PrefPath("hide-cover.txt");
                if(showCover)File.Delete(file);else File.WriteAllText(file,"1");
            }catch{}
        };
        var bigArt=new ToolStripMenuItem("Large cover"){Checked=largeArt,CheckOnClick=true,Enabled=showCover};
        art.CheckedChanged+=(_,_)=>bigArt.Enabled=showCover;
        bigArt.CheckedChanged+=(_,_)=>{
            largeArt=bigArt.Checked;
            try{
                var file=PrefPath("small-cover.txt");
                if(largeArt)File.Delete(file);else File.WriteAllText(file,"1");
            }catch{}
        };
        var rem=remainingItem=new ToolStripMenuItem("Remaining time"){CheckOnClick=true};
        rem.CheckedChanged+=(_,_)=>{remaining=rem.Checked;previous=null;try{File.WriteAllText(Pref("remaining"),remaining.ToString());}catch{}};
        rem.Checked=bool.TryParse(ReadPref(Pref("remaining")),out bool left)&&left;
        var choices=new[]{"Graphical player","Classic","Two lines"}.Select(label=>new ToolStripMenuItem(label)).ToArray();
        foreach(var choice in choices){
            choice.Checked=choice==choices[view];
            choice.Click+=(_,_)=>{
                view=Array.IndexOf(choices,choice);
                foreach(var c in choices)c.Checked=c==choice;
                try{File.WriteAllText(setting,view.ToString());}catch{}
                Test("");noticeAt=-5000;demo=song==null?Now+10000:0;
            };
        }
        views=choices;largeItem=bigArt;QuickMenu(menu,bigArt,choices);
        tray.ContextMenuStrip=menu;
        Remember();menu.Closed+=(_,_)=>{if(!closing)Sync();};
        tray.Visible=true;
        timer.Tick+=Tick;timer.Start();
    }
    [STAThread] static void Main(string[] args){
        ApplicationConfiguration.Initialize();
        if(args.Contains("--test-modes")){
            var n=new Nova();n.timer.Stop();n.tray.Visible=false;n.settings=new Options{Night=false,Name="NovaTrack",Shift=false};
            Task.Run(async()=>{
                n.readings=MonitorData.Read(false);
                n.stats=MonitorData.Sample(new()).Item1;
                var passed=new List<string>();
                foreach(string mode in new[]{"idle","game","night","player","notice","off"}){
                    n.Test(mode);
                    if(mode=="notice")n.Notify(Alert.Preview,"BT + Arctis");
                    if(mode=="off")n.Off();
                    for(int i=0;i<8;i++){await n.Send(null);await Task.Delay(65);}
                    if(n.previewPixels==null||n.previewPixels.Any(x=>x!=0)==(mode=="off"))throw new Exception(mode);
                    passed.Add(mode);
                }
                File.WriteAllText("modes.txt",string.Join(", ",passed));
            }).GetAwaiter().GetResult();return;
        }
        if(args.Contains("--charge-test")){ChargeTest();return;}
        if(args.Contains("--regression")){Regression();return;}
        if(args.Contains("--studio-test")){StudioTest();return;}if(args.Contains("--menu-test")){MenuTest();return;}
        if(args.Contains("--dock-check")){
            var n=new Nova();n.timer.Stop();n.tray.Visible=false;
            Task.Run(async()=>{
                n.readings=MonitorData.Read(false);

                n.Replay();await n.Send(null);
                if(n.screenName!="Startup")throw new Exception();
                n.ShowGpu();await n.Send(null);
                if(n.screenName!="GPU")throw new Exception();
                n.ShowGpu();n.readings=new(36,true,true);n.settings.Discord=true;
                await n.Send(sample);
                if(!n.released||n.active)throw new Exception();
                await Task.Delay(2500);
                n.readings=new(36,true,false);await n.Send(sample);
                if(!n.active||n.released)throw new Exception();

                File.WriteAllText("dock-test.txt","GameSense intro, GPU, simulated Discord release and return OK");
            }).GetAwaiter().GetResult();return;
        }
        if(args.Contains("--dashboard-test")){DashboardTest();return;}
        if(args.Contains("--live-test")){LiveTest();return;}
        if(args.Contains("--art-test")){
            var n=new Nova();n.timer.Stop();n.tray.Visible=false;
            Task.Run(async()=>{
                var s=await n.Read();
                foreach(int h in Oled.Heights){
                    var bits=Oled.Render(h,"Night Ride","NovaTrack","1:23","3:45",83d/225,240,true,cover:n.Art(h));
                    if(bits.Length!=16*h)throw new Exception();
                }
                File.WriteAllText("art-test.txt",$"player={s!=null}, cover={n.cover!=null}");
            }).GetAwaiter().GetResult();return;
        }
        if(args.Contains("--preview")){
            foreach(var h in Oled.Heights)Oled.Render(h,"Night Ride","NovaTrack","1:23","3:45",83d/225,240,true);
            return;
        }
        if(args.Contains("--check")){
            var n=new Nova();n.timer.Stop();n.tray.Visible=false;
            Task.Run(async()=>{
                n.skipIntro=true;var s=await n.Read(); n.RefreshButtons();
                if(Clock(83.7)!="1:23"||Clock(3665)!="1:01:05"||Clock(0)!="0:00")throw new Exception();
                await n.Send(sample);
                await Task.Delay(1100);
                await n.Send(sample);
                if(n.timeText!="1:23 / 3:45")throw new Exception(n.timeText);
                await n.Send(s);
                string info=n.timeText;
                await Task.Delay(1300);
                await n.Send(s);
                if(Scroll("1234567890123456Ő",16,2200)!="234567890123456Ő")throw new Exception();
                File.WriteAllText("check.txt",$"art={n.cover!=null} prev={n.prevButton.Enabled} toggle={n.playButton.Enabled} next={n.nextButton.Enabled} stop={n.stopButton.Enabled} "+info+" -> "+n.timeText+" GG OK, scroll OK, sessions="+n.manager.GetSessions().Count+", playing="+(s!=null));
            }).GetAwaiter().GetResult();return;
        }
        using var mutex=new Mutex(true,"Local\\NovaTrackDesktop",out bool first);
        if(first){
            var n=new Nova();n.SetKey();n.Watch();if(n.settings.Updates)n.Updates();
            if(args.Contains("--panel"))n.OpenPanel();
            Application.Run(n);
        }else if(EventWaitHandle.TryOpenExisting(@"Local\NovaTrackPanelEvent",out var signal)){
            using(signal)signal.Set();
        }
    }
}
