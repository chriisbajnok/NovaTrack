using Microsoft.Web.WebView2.Core;
partial class Nova {
    static void StudioTest(){
        var n=new Nova();n.settings=new Options();n.testingUi=true;n.timer.Stop();n.tray.Visible=false;
        async void Run(object sender,EventArgs args){
            Application.Idle-=Run;
            try{
                // Use deterministic demo data for screenshots.
                n.charge=new("wireless",5);n.stats=new Stats("12%","38%","24%","2.1 GB","144",true);
                n.readings=new(53,true,false);n.source="YouTube Music";
                n.song=new("Night Ride","NovaTrack");n.duration=220;n.position=84;n.bound=true;n.screenName="Player";n.settings.Name="NovaTrack";n.prevButton.Enabled=n.nextButton.Enabled=n.playButton.Enabled=n.stopButton.Enabled=true;
                                n.previewPixels=Oled.Render(64,n.song.Title,n.song.Artist,"1:24","3:40",84d/220,1800,display:new Display(n.source,false));
                using(var sheet=new Bitmap(3*136*3,4*72*3)){
                    using var canvas=Graphics.FromImage(sheet);canvas.Clear(Color.FromArgb(24,30,39));
                    int row=0;
                    foreach(int h in Oled.Heights){
                        for(int i=1;i<=3;i++){
                            int[] Frame(long t,string title)=>Oled.Design(h,Preset(i),t,title,"NovaTrack","1:18 / 1:55",.68,false,"","","YouTube Music");
                            string longTitle="New Track | Long song title with accents ÉŐ";
                            if(i!=2&&!Frame(0,longTitle).SequenceEqual(Frame(1200,longTitle))||Frame(0,longTitle).SequenceEqual(Frame(3700,longTitle)))throw new Exception("Scroll");
                            var bits=Frame(0,"Night Ride");
                            int left=((i-1)*136+4)*3,top=(row*72+4)*3;
                            canvas.FillRectangle(Brushes.Black,left,top,384,h*3);
                            for(int y=0;y<h;y++)for(int x=0;x<128;x++)if((bits[y*16+x/8]&(128>>(x%8)))!=0)canvas.FillRectangle(Brushes.White,left+x*3,top+y*3,3,3);
                        }
                        row++;
                    }
                    sheet.Save("layouts.png",System.Drawing.Imaging.ImageFormat.Png);
                }
                foreach(var h in Oled.Heights){
                    void Verify(int[] f){if(f.Length!=h*16||!f.Any(b=>b!=0))throw new Exception("Invalid frame");}
                    for(int i=0;i<9;i++)Verify(Oled.BootFrame(h,5900,n.settings,i,null));
                    for(int i=0;i<8;i++)Verify(Oled.IdleFrame(h,i,6289,n.settings,n.stats,n.GPU,"Clear",6));
                    for(int i=0;i<4;i++){var f=n.Design(h,Preset(i));Verify(f);for(int ms=0;ms<2800;ms+=37)Oled.Pill(f,h,"BT + Arctis",ms);}
                    for(int i=0;i<3;i++)Verify(Oled.GameFrame(h,i,"Test","00:01:05","— FPS","23%","2 GB","45°C"));
                    Verify(Oled.NightFrame(h,"Test",300));
                }
                using(var img=new Bitmap(128,64)){
                    using(var g=Graphics.FromImage(img)){g.Clear(Color.Black);g.FillEllipse(Brushes.White,8,2,50,50);}
                    img.Save("import-test.gif",System.Drawing.Imaging.ImageFormat.Gif);
                }
                n.settings.Boot=Clip.Load("import-test.gif");if(!Oled.BootFrame(52,100,n.settings,9,null).Any(v=>v!=0))throw new Exception("GIF");
                var other=new Song("Different title","NovaTrack");
                n.PlaybackNotice(other,false);
                n.PlaybackNotice(other,true);
                if(n.Showing)throw new Exception("Track change notification");
                n.paused=true;n.PlaybackNotice(n.song,false);
                if(!n.Showing||n.notice!="Paused")throw new Exception("Pause notification");
                n.paused=false;n.PlaybackNotice(n.song,true);
                if(n.notice!="Playing")throw new Exception("Resume notification");
                n.noticeAt=-5000;
                AnimationPreview(0,"orbit.gif");AnimationPreview(7,"particles.gif");AnimationPreview(6,"terminal.gif");
                n.OpenPanel();
                for(int i=0;i<40&&!n.ready;i++)await Task.Delay(100);
                if(!n.ready)throw new Exception("UI not ready "+n.panel?.Visible+" "+n.web?.Source+" "+(n.web?.CoreWebView2==null?"null":await n.web.CoreWebView2.ExecuteScriptAsync("JSON.stringify([location.href,document.body?.innerText.slice(0,200),typeof send,typeof chrome])")));
                var core=n.web.CoreWebView2;
                await Task.Delay(1350);
                async Task Shot(string name){
                    await Task.Delay(500);
                    using var file=File.Create(name+".png");await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,file);
                }
                if(await core.ExecuteScriptAsync("Object.keys(nav()).includes('stars')")!="false")throw new Exception("Favorites tab");await Shot("home");
                await core.ExecuteScriptAsync("go('settings')");
                await Shot("theme");
                await core.ExecuteScriptAsync("send('set',false,'Motion')");
                await Task.Delay(180);
                if(n.settings.Motion||await core.ExecuteScriptAsync("document.body.classList.contains('still')")!="true")throw new Exception("Motion setting");
                await core.ExecuteScriptAsync("send('set',true,'Motion')");
                await Task.Delay(180);
                foreach(bool enabled in new[]{false,true}){
                    await core.ExecuteScriptAsync("document.querySelector('.box .switch').click()");
                    await Task.Delay(250);
                    if(n.settings.Neon!=enabled||Options.Load().Neon!=enabled||await core.ExecuteScriptAsync("document.body.classList.contains('neon')")!=(enabled?"true":"false"))throw new Exception("Neon preference");
                }
                await core.ExecuteScriptAsync("go('home');send('set',1,'Accent')");await Shot("violet");
                await core.ExecuteScriptAsync("send('set',0,'Accent')");await Task.Delay(250);
                await core.ExecuteScriptAsync("openPower()");await Shot("power");
                await core.ExecuteScriptAsync("selectDevice(true)");await Shot("station");
                await core.ExecuteScriptAsync("selectDevice(false);$('powerDialog').close()");
                if(await core.ExecuteScriptAsync("(()=>{const sidebar=document.querySelector('aside');go('player');go('idle');go('home');return sidebar===document.querySelector('aside')&&sidebar.querySelector('.sel').dataset.nav==='home'&&!!$('powerBadge')})()")!="true")throw new Exception("Rapid page switch");
                n.panel.ClientSize=new Size(810,590);
                await core.ExecuteScriptAsync("openPower()");await Shot("powerSmall");
                await core.ExecuteScriptAsync("$('powerDialog').close()");n.panel.ClientSize=new Size(1100,750);((StudioWindow)n.panel).CaptureBar();
                if(!((StudioWindow)n.panel).DarkCaption)throw new Exception("DWM caption");
                foreach(bool expected in new[]{true,false}){
                    await core.ExecuteScriptAsync("document.querySelector('#nightSwitch').click()");
                    await Task.Delay(180);
                    if(n.settings.Night!=expected||Options.Load().Night!=expected)throw new Exception("Night toggle");
                }
                var playerFrame=n.previewPixels;
                async Task PageShot(string page,int[] pixels){
                    n.previewPixels=pixels;n.Push();
                    await core.ExecuteScriptAsync("go('"+page+"')");
                    await Shot(page);
                }
                n.settings.Player=2;n.Sync();
                await PageShot("player",n.Design(64,Preset(2)));
                n.settings.Player=0;n.settings.Scene=7;n.settings.Boot=null;n.Sync();
                await PageShot("boot",Oled.BootFrame(64,5640,n.settings,7,53));
                n.gameName="cs2";n.gameStart=Now-1483000;
                await PageShot("gaming",Oled.GameFrame(64,0,"cs2","00:24:43","144 FPS","24%","2.1 GB","53°C"));
                n.gameName="";n.settings.Idle=1;n.Sync();
                n.previewPixels=Oled.IdleFrame(64,1,950,n.settings,n.stats,n.GPU,"Clear",6);
                await core.ExecuteScriptAsync("go('idle')");
                await Shot("idle");n.previewPixels=playerFrame;
                var result=await core.ExecuteScriptAsync("(()=>{try{for(let k of Object.keys(nav())){go(k);if(!document.querySelector('h1'))throw k}go('edit');return 'ok'}catch(e){return String(e)}})()");
                if(result!="\"ok\"")throw new Exception("Navigation: "+result);
                await Shot("editor");
                await core.ExecuteScriptAsync("go('player');load(2)");
                await Task.Delay(300);
                if(await core.ExecuteScriptAsync("page==='edit'&&draft.Name==='Vinyl'&&slot===-2&&!!$('design')")!="true")throw new Exception("Open player in editor");
                await core.ExecuteScriptAsync("load(0)");
                await Task.Delay(200);
                await core.ExecuteScriptAsync("go('home')");
                n.panel.ClientSize=new Size(810,590);await Shot("small");n.panel.ClientSize=new Size(1100,750);
                await core.ExecuteScriptAsync("go('alerts')");
                                n.events.Enqueue(("Arctis Nova Pro Wireless",true));n.Pulse();
                if(!n.btStatus.Contains("Arctis Nova Pro Wireless")||!n.notice.Contains("Arctis Nova Pro Wireless"))throw new Exception("Bluetooth name");
                n.previewPixels=(int[])playerFrame.Clone();Oled.Pill(n.previewPixels,64,"BT + Arctis",650);n.Push();
                await Shot("alerts");n.previewPixels=playerFrame;
                Alert[] types=[Alert.Pause,Alert.Resume,Alert.Connected,Alert.Disconnected];
                for(int i=0;i<types.Length;i++){
                    foreach(bool enabled in new[]{false,true}){
                        await core.ExecuteScriptAsync($"document.querySelectorAll('.alertLine .switch')[{i}].click()");
                        await Task.Delay(150);
                        n.settings=Options.Load();
                        foreach(var a in types){
                            n.noticeAt=-5000;n.Notify(a,"Test");
                            if(n.Showing!=(enabled||a!=types[i]))throw new Exception($"Filter {types[i]} {a} {enabled}");
                        }
                    }
                }
                n.noticeAt=-5000;n.settings.Island=false;
                foreach(var a in types)n.Notify(a,"Muted");
                if(n.Showing)throw new Exception("Master mute");
                n.settings.Island=true;n.muteEnd=Now+5000;
                foreach(var a in types)n.Notify(a,"Muted");
                if(n.Showing)throw new Exception("Timer mute");
                n.muteEnd=0;
                await core.ExecuteScriptAsync("document.querySelector('.tryAlert').click()");
                await Task.Delay(150);
                if(!n.Showing)throw new Exception("Notification test");
                await core.ExecuteScriptAsync("go('edit');$('kind').value=5;add();change('X',13);send('save',-1)");
                await Task.Delay(280);
                if(n.settings.Designs.Last().Layers.Last().X!=13||Options.Load().Player!=n.settings.Player)throw new Exception("Editor save");
                                await core.ExecuteScriptAsync("idx=0;openIcons();selectIcon(builtin[6]);$('saveIcon').click()");
                await Task.Delay(350);
                await Shot("icons");
                if(n.settings.Icons.Count!=1||Options.Load().Icons.Count!=1)throw new Exception("Library save");
                await core.ExecuteScriptAsync("applyIcon()");
                await Task.Delay(180);
                if(n.draft.Layers[0].Style!="pixel")throw new Exception("Icon placement");
                var originalIcon=n.draft.Layers[0];int count=n.draft.Layers.Count;
                await core.ExecuteScriptAsync("openIcons(true);selectIcon(builtin[1]);applyIcon()");
                await Task.Delay(200);
                if(n.draft.Layers.Count!=count+1||n.draft.Layers[0]!=originalIcon)throw new Exception("Icon add replaced selection");
                await core.ExecuteScriptAsync("go('settings');send('set',3,'Accent')");
                await Task.Delay(180);
                await core.ExecuteScriptAsync("resetDialog();$('resetDialog').querySelector('.prime').click()");
                await Task.Delay(220);
                if(n.settings.Accent!=0||n.settings.Icons.Count!=1||n.settings.Designs.Count!=1||n.settings.Name!="NovaTrack")throw new Exception("Reset");
                await core.ExecuteScriptAsync("document.querySelector('.undo').click()");
                await Task.Delay(200);
                if(Options.Load().Accent!=3)throw new Exception("Undo reset");
                await core.ExecuteScriptAsync("send('undo')");
                await Task.Delay(180);
                if(n.settings.Accent!=0)throw new Exception("Undo accent");
                n.panel.ClientSize=new Size(993,650);var originalSize=n.panel.ClientSize;
                await core.ExecuteScriptAsync("send('mini')");
                await Shot("mini");
                await core.ExecuteScriptAsync("send('mini');send('full')");
                await Task.Delay(200);
                await core.ExecuteScriptAsync("send('full')");
                await Task.Delay(300);
                if(n.panel.ClientSize!=originalSize||n.full||n.mini||!((StudioWindow)n.panel).DarkCaption)throw new Exception("Window test");
                n.stats=MonitorData.Sample(new()).Item1;
                File.WriteAllText("results.txt",result+" "+n.stats+" "+n.GPU+" BT "+n.watches.Count);
            }catch(Exception e){File.WriteAllText("results.txt",e.ToString());Environment.ExitCode=1;}
            finally{Application.Exit();}
        }
        Application.Idle+=Run;Application.Run();
    }
}
