using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Text.Json;
using System.Text.Json.Nodes;
partial class Nova {
    ToolStripMenuItem[] views;
    ToolStripMenuItem largeItem;
    WebView2 web;
    Layout draft=Preset(0);
    int draftSlot=-4;
    bool editing,mini,full,ready,testingUi;
    string page="home";
    string StarName=>song==null?"":Scroll(song.Artist+" — "+song.Title,240,0);
    void Star(){
        if(song==null)return;
        if(!settings.Stars.Remove(StarName))settings.Stars.Insert(0,StarName);
        if(settings.Stars.Count>500)settings.Stars.RemoveAt(500);
        settings.Save();
        Sync();
    }
    void SetKey(){
        shortcut?.Dispose();
        shortcut=new Shortcut(()=>{switch(settings.Action){
            case "panel":OpenPanel();break;case "play":playButton.PerformClick();break;
            case "next":nextButton.PerformClick();break;case "idle":Test("idle");break;
            case "star":Star();break;case "off":Off();break;default:ShowGpu();break;
        }},(Keys)settings.Key[0]);
    }
    void Off(){bool off=Now<offEnd;Test("");offEnd=off?0:Now+900000;Sync();}
    void Profile(int i){
        layoutStart=Now;settings.Player=i;if(view!=0)views[0].PerformClick();
        Test("player");settings.Save();Sync();
    }
    void Page(string name){page=name;editing=name=="edit";if(mini)Message("{\"cmd\":\"mini\"}");if(full)Message("{\"cmd\":\"full\"}");OpenPanel();Sync();}
    Rectangle regularBounds;
    bool regularMax,fullWasMax;
    void ToggleMini(){
        if(full)ToggleFull();
        if(!mini){
            regularMax=panel.WindowState==FormWindowState.Maximized;
            regularBounds=regularMax?panel.RestoreBounds:panel.Bounds;
        }
        panel.WindowState=FormWindowState.Normal;
        mini=!mini;panel.TopMost=mini&&settings.MiniTop;
        panel.MinimumSize=mini?new Size(360,168):new Size(810,590);
        if(mini)panel.ClientSize=new Size(420,146);
        else{panel.Bounds=regularBounds;if(regularMax)panel.WindowState=FormWindowState.Maximized;}
    }
    void ToggleFull(){
        if(!full)fullWasMax=panel.WindowState==FormWindowState.Maximized;
        full=!full;
        panel.WindowState=FormWindowState.Normal;
        panel.FormBorderStyle=full?FormBorderStyle.None:FormBorderStyle.Sizable;
        if(full||fullWasMax)panel.WindowState=FormWindowState.Maximized;
    }
    void OpenPanel(){
        if(panel!=null&&!panel.IsDisposed){if(panel.WindowState==FormWindowState.Minimized)panel.WindowState=full?FormWindowState.Maximized:FormWindowState.Normal;panel.Show();panel.Activate();return;}
        panel=new StudioWindow{Text="NovaTrack Studio",Icon=Identity.AppIcon,BackColor=Color.FromArgb(12,16,23),StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(1100,750),MinimumSize=new Size(810,590)};
        var form=panel;
        ((StudioWindow)form).Theme(settings.Neon);
        var ui=web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=form.BackColor};
        form.Controls.Add(ui);
        var refresh=new System.Windows.Forms.Timer{Interval=170};
        refresh.Tick+=(_,_)=>{if(form.WindowState!=FormWindowState.Minimized)Push();};
        form.FormClosed+=(_,_)=>{refresh.Dispose();ready=editing=mini=full=false;web=null;panel=null;};
        form.Shown+=async(_,_)=>{
            try{
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaTrack","Studio"));
                if(form.IsDisposed)return;await ui.EnsureCoreWebView2Async(env);
                var core=ui.CoreWebView2;
                core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
                core.Settings.IsStatusBarEnabled=false;
                core.NewWindowRequested+=(_,e)=>e.Handled=true;
                const string artRoot="https://assets.novatrack.invalid/";
                core.AddWebResourceRequestedFilter(artRoot+"*", CoreWebView2WebResourceContext.Image);
                core.WebResourceRequested+=(_,e)=>{
                    var name=e.Request.Uri switch {
                        artRoot+"headset.png"=>"headset.png",
                        artRoot+"dock.png"=>"dock.png",
                        _=>null
                    };
                    if(name!=null)e.Response=env.CreateWebResourceResponse(
                        typeof(Nova).Assembly.GetManifestResourceStream(name),200,"OK","Content-Type: image/png");
                };
                bool firstPage=true;core.NavigationStarting+=(_,e)=>{e.Cancel=!firstPage;firstPage=false;};
                core.WebMessageReceived+=(_,e)=>{if(e.Source=="about:blank")Message(e.WebMessageAsJson);};
                using var reader=new StreamReader(typeof(Nova).Assembly.GetManifestResourceStream("ui"));
                using var logo=new MemoryStream();using(var icon=Identity.AppIcon.ToBitmap())icon.Save(logo,System.Drawing.Imaging.ImageFormat.Png);
                core.NavigateToString(reader.ReadToEnd().Replace("LOGO_DATA",Convert.ToBase64String(logo.ToArray())));
                refresh.Start();
            }catch(Exception e){if(!form.IsDisposed){File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"panel-error.txt"),e.Message);form.Close();OpenLegacy();}}
        };
        if(testingUi){form.Opacity=0;form.ShowInTaskbar=false;}
        form.Show();
    }
    void SendUi(object data){
        if(!ready||web==null)return;
        try{web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(data));}catch{}
    }
    static string Bits(int[] data)=>data==null?"":Convert.ToBase64String(Array.ConvertAll(data,n=>(byte)n));
    static object Bare(Layout l)=>new{l.Name,l.Layers,has=l.Image!=null};
    static string StartupLink=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"NovaTrack.lnk");
    static void ToggleStartup(){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(StartupLink);
        if(File.Exists(StartupLink)){
            if(!string.Equals(link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))throw new IOException();
            File.Delete(StartupLink);
        }else{
            link.TargetPath=Application.ExecutablePath;
            link.WorkingDirectory=AppContext.BaseDirectory;
            link.Save();
        }
    }
    void Sync(){
        Remember();
        if(!testingUi&&!closing)UpdateChargeIcon();
        if(!ready)return;
        if(settings.SaveFailed)SendUi(new{error=T("A mentés sikertelen. A módosítás csak az alkalmazás bezárásáig él.","Save failed. Changes will last only for this session.")});
        var o=settings;
        if(panel is StudioWindow studio)studio.Theme(o.Neon);
        SendUi(new{page,mini,full,undo=history.Count,draftSlot,draft=Bare(draft),presets=Enumerable.Range(0,4).Select(i=>Bare(Preset(i))),designs=o.Designs.Select(Bare),
            cfg=new{o.Motion,o.MiniTop,startup=File.Exists(StartupLink),o.TrayCharge,o.LowCharge,o.Name,o.Scene,o.Intro,o.Rotate,o.Discord,o.Shift,o.Island,o.Bluetooth,o.BtDisconnected,o.AlertPause,o.AlertResume,o.Icons,o.Night,o.From,o.To,o.Idle,o.Seconds,o.Length,o.Shuffle,o.Neon,o.Accent,o.English,o.Updates,o.Gaming,o.Quiet,o.City,o.Caption,o.Key,o.Action,o.Games,o.Player,o.Stars,boot=o.Boot!=null,badge=o.Badge!=null,view,clockOn,browserMusic,showCover,largeArt,remaining,hot=shortcut?.Active==true}});
        Push();
    }
    void Push(){
        if(!ready||closing)return;
        double pos=Math.Clamp(position+(Now-anchor)*speed/1000d,0,duration);
        SendUi(new{live=true,charge,bits=Bits(previewPixels),edit=editing?Bits(Design(64,draft)):"",screenName,bound,stats,GPU,gameName,RunTime,weather,temp,btStatus,connected=testingUi?"":ConnectedNames(),updateInfo=settings.Updates?updateInfo:"",watch=watches.Count,paused,title=song?.Title,artist=song?.Artist,source,star=settings.Stars.Contains(StarName),time=song!=null&&duration>0?Clock(pos)+" / "+Clock(duration):"",pct=duration>0?100*pos/duration:0,
        sleep=Math.Max(0,(sleepEnd-Now+999)/1000),mute=Now<muteEnd,off=Now<offEnd,trial=Testing,released,bridge=readings.Bridge,buttons=new[]{prevButton,playButton,nextButton,stopButton}.Select(b=>b.Enabled)});
    }
    void ToggleNight(){
        Config("Night",JsonSerializer.SerializeToElement(!settings.Night));
        Sync();
    }
    void Config(string k,JsonElement val){
        var prop=typeof(Options).GetProperty(k);
        if(prop==null||!(prop.PropertyType.IsPrimitive||prop.PropertyType==typeof(string)))throw new InvalidDataException();
        if(k=="Bluetooth")settings.BtDisconnected=settings.BtDisconnected;
        var old=prop.GetValue(settings);
        try{prop.SetValue(settings,val.Deserialize(prop.PropertyType));settings.Validate();}
        catch{prop.SetValue(settings,old);throw;}
        if(!Allowed(activeAlert))noticeAt=-5000;
        if(k is "Key" or "Action")SetKey();
        if(k=="Night"&&trial=="night")trialEnd=0;
        if(k is "Gaming" or "Discord")nextSensor=0;
        if(k=="Updates"){updateInfo="";if(settings.Updates)Updates();}
        if(k is "English" or "City"){weather="";temp=null;forecastAt=0;}
        if(k=="Rotate"&&settings.Rotate){clockItem.Checked=true;if(view!=0)views[0].PerformClick();}
        if(k=="Idle"){clockItem.Checked=true;if(view!=0)views[0].PerformClick();Test("idle");}
        settings.Save();sent=0;
    }
    void FileAction(string kind){
        bool layout=kind.EndsWith("layout");
        if(kind.StartsWith("export")){
            using var save=new SaveFileDialog{FileName=layout?"NovaTrack-layout.json":"NovaTrack-settings.json",Filter="NovaTrack JSON|*.json"};
            if(save.ShowDialog(panel)==DialogResult.OK)File.WriteAllText(save.FileName,layout?JsonSerializer.Serialize(draft):JsonSerializer.Serialize(new{settings,view,clockOn,browserMusic,showCover,largeArt,remaining}));
            return;
        }
        bool json=kind.StartsWith("import");
        using var pick=new OpenFileDialog{Filter=json?"NovaTrack JSON|*.json":"OLED|*.gif;*.png;*.jpg;*.jpeg;*.bmp"};
        if(pick.ShowDialog(panel)!=DialogResult.OK)return;
        if(!json){
            var clip=Clip.Load(pick.FileName);
            if(kind=="boot"){settings.Boot=clip;settings.Scene=9;}
            if(kind=="badge"){settings.Badge=clip;settings.Idle=7;clockItem.Checked=true;if(view!=0)views[0].PerformClick();Test("idle");}
            if(kind=="image"){
                var layers=draft.Layers.ToList();
                if(layers.All(l=>l.Type!="image")&&layers.Count>=20)throw new InvalidDataException();
                if(layers.All(l=>l.Type!="image"))layers.Insert(0,new("image","",0,0,128,64,""));
                draft=draft with{Image=clip,Layers=layers};
            }
        }else{
            if(new FileInfo(pick.FileName).Length>15000000)throw new InvalidDataException();
            using var doc=JsonDocument.Parse(File.ReadAllText(pick.FileName));
            var root=doc.RootElement;
            if(layout){var l=root.Deserialize<Layout>();new Options{Designs=[l]}.Validate();draft=l;draftSlot=-5;}
            else{
                var o=root.GetProperty("settings").Deserialize<Options>();o.Validate();
                var v=views[root.GetProperty("view").GetInt32()];
                var flags=new[]{"clockOn","browserMusic","showCover","largeArt","remaining"}.Select(k=>root.GetProperty(k).GetBoolean()).ToArray();
                if(MessageBox.Show(panel,T("Lecseréled a beállításokat?","Replace settings?")+"   "+o.City+(o.Updates?" + GitHub":""),"NovaTrack",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                ApplyPreferences(new(o,Array.IndexOf(views,v),flags[0],flags[1],flags[2],flags[3],flags[4]));
                return;
            }
        }
        settings.Save();
    }
    void Message(string raw){
        try{
            using var doc=JsonDocument.Parse(raw);var m=doc.RootElement;
            string cmd=m.GetProperty("cmd").GetString();
            m.TryGetProperty("val",out var val);string s=val.ToString();
            int I()=>val.GetInt32();
            switch(cmd){
                case "ready":ready=true;editing=page=="edit";break;
                case "page":page=s;editing=s=="edit";Push();return;
                case "undo":UndoSettings();break;
                case "reset":ResetSettings();break;
                case "addIcon":
                    if(!Options.PixelIcon(s)||settings.Icons.Count>=48)throw new InvalidDataException();
                    if(!settings.Icons.Contains(s))settings.Icons.Add(s);
                    settings.Save();break;
                case "removeIcon":settings.Icons.Remove(s);settings.Save();break;
                case "startup":if(!testingUi)ToggleStartup();break;
                case "night":ToggleNight();return;
                case "set":Config(m.GetProperty("key").GetString(),val);break;
                case "check":
                    new[]{clockItem,browserItem,artItem,largeItem,remainingItem}[I()].PerformClick();
                    if(I()==0&&clockOn&&view!=0)views[0].PerformClick();
                    break;
                case "view":views[I()].PerformClick();break;
                case "player":Profile(I());break;
                case "play":new[]{prevButton,playButton,nextButton,stopButton}[I()].PerformClick();return;
                case "star":Star();return;
                case "unstar":settings.Stars.Remove(s);settings.Save();break;
                case "test":Test(s);break;
                case "notice":Notify(Alert.Preview,s);break;
                case "boot":Replay();break;
                case "gpu":ShowGpu();break;
                case "off":Off();return;
                case "mute":muteEnd=Now<muteEnd?0:Now+1800000;break;
                case "sleep":sleepEnd=I()==0?0:Now+I()*60000L;break;
                case "discord":Rest(false);suppressDiscord=released;discordManual=!released;gpuUntil=0;skipIntro=true;sent=demo=0;break;
                case "mini":ToggleMini();break;
                case "pin":panel.TopMost=!panel.TopMost;SendUi(new{pin=panel.TopMost});return;
                case "full":ToggleFull();break;
                case "file":FileAction(s);break;
                case "clear":if(s=="badge")settings.Badge=null;else draft=draft with{Image=null};settings.Save();break;
                case "load":
                    int index=I();
                    if(index<0||index>=4+settings.Designs.Count)throw new InvalidDataException();
                    draft=index<4?Preset(index):settings.Designs[index-4];
                    draftSlot=index-4;page="edit";editing=true;layoutStart=Now;break;
                case "draft":
                    var l=val.Deserialize<Layout>() with{Image=draft.Image};new Options{Designs=[l]}.Validate();draft=l;Push();return;
                case "save":
                    int idx=I();if(idx<0){if(settings.Designs.Count>=24)throw new InvalidDataException();idx=settings.Designs.Count;settings.Designs.Add(draft);}else settings.Designs[idx]=draft;
                    draftSlot=idx;Profile(idx+4);return;
                case "delete":
                    int slot=I();settings.Designs.RemoveAt(slot);
                    if(draftSlot==slot){draftSlot=-4;draft=Preset(0);}
                    else if(draftSlot>slot)draftSlot--;
                    foreach(var key in settings.Games.Keys.ToList()){int j=settings.Games[key];if(j>=slot+3)settings.Games[key]=j==slot+3?0:j-1;}
                    if(settings.Player==slot+4)settings.Player=0;
                    else if(settings.Player>slot+4)settings.Player--;
                    if(gameLayout==slot+3)gameLayout=0;else if(gameLayout>slot+3)gameLayout--;
                    nextSensor=sent=0;settings.Save();break;
                case "game":
                    var name=m.GetProperty("key").GetString().Trim().ToLowerInvariant();if(name.EndsWith(".exe"))name=name[..^4];
                    if(name.Length is 0 or >120)throw new InvalidDataException();
                    var games=new Dictionary<string,int>(settings.Games,StringComparer.OrdinalIgnoreCase);
                    if(I()<0)games.Remove(name);else games[name]=I();
                    new Options{Games=games,Designs=settings.Designs}.Validate();settings.Games=games;nextSensor=0;settings.Save();break;
            }
            Sync();
        }catch(Exception){SendUi(new{error=T("Ellenőrizd az adatokat vagy a fájl méretét.","Check the values or file size.")});Sync();}
    }
}
