partial class Nova {
    static Layout Preset(int id)=>id switch{
        1=>new("Focus",[new("title","",2,1,124,23,"Bold","center"),new("artist","",2,25,124,15,"Regular","center"),new("bar","",4,44,120,4,"","track"),new("time","",1,49,126,14,"Mono","center")]),
        2=>new("Vinyl",[new("icon","◎",2,2,36,36,"","disc"),new("title","",41,1,85,21,"Bold","left"),new("artist","",41,22,85,16,"Regular","left"),new("bar","",3,43,122,4,"","track"),new("time","",1,48,126,15,"Mono","center")]),
        3=>new("Split",[new("source","",2,0,85,14,"Mono","left"),new("clock","",88,0,38,14,"Mono","right"),new("bar","",2,16,124,4,"","track"),new("title","",2,21,124,16,"Bold","left"),new("artist","",2,37,124,13,"Regular","left"),new("time","",1,50,126,14,"Mono","center")]),
        _=>new("Studio",[new("icon","▶",2,11,23,20,""),new("title","",27,6,101,16,"Bold"),new("artist","",27,26,101,12,""),new("time","",1,48,90,12,"Mono"),new("bar","",87,53,40,4,"")])
    };
    string T(string hu,string en)=>settings.English?en:hu;
    string notice="",trial="",weather="",gameName="";
    int? temp;int gameLayout,bootId;
    long noticeAt=-5000,trialEnd,gameStart,muteEnd,offEnd,sleepEnd;
    bool Testing=>Now<trialEnd;
    bool InGame=>Testing?trial=="game":settings.Gaming&&gameName!="";
    bool NightTime=>Testing?trial=="night":settings.Night&&settings.From!=settings.To&&(settings.From<settings.To?DateTime.Now.Hour>=settings.From&&DateTime.Now.Hour<settings.To:DateTime.Now.Hour>=settings.From||DateTime.Now.Hour<settings.To);
    enum Alert { Preview, Pause, Resume, Connected, Disconnected, Battery }
    Alert activeAlert;
    bool Allowed(Alert kind)=>kind==Alert.Preview||settings.Island&&Now>=muteEnd&&!(InGame&&settings.Quiet)&&(kind switch{
        Alert.Battery=>settings.LowCharge,
        Alert.Pause=>settings.AlertPause,
        Alert.Resume=>settings.AlertResume,
        Alert.Connected=>settings.Bluetooth,
        Alert.Disconnected=>settings.BtDisconnected,


        _=>false
    });
    bool Showing=>Now-noticeAt<2800&&Allowed(activeAlert);
    void Notify(Alert kind,string msg){
        if(!Allowed(kind))return;
        if(kind==Alert.Preview&&!Testing){
            Test("player");trialEnd=Now+2800;
        }
        activeAlert=kind;notice=msg;noticeAt=Now;sent=0;
    }
    void Test(string mode){
        Rest(false);skipIntro=true;forceIntro=false;offEnd=gpuUntil=demo=0;trial=mode;trialEnd=mode==""?0:Now+12000;sent=0;
    }
    string GPU=>Readings.Degrees(readings.Gpu);
    string FPS=>stats.Fps+" FPS";
    string RunTime=>TimeSpan.FromMilliseconds(Math.Max(0,Now-(Testing?trialEnd-12000:gameStart))).ToString(@"hh\:mm\:ss");
    long layoutStart;
    int[] Design(int h,Layout l,bool example=false){
        bool mock=example||song==null;
        double pos=Math.Clamp(position+(Now-anchor)*speed/1000d,0,duration);
        return Oled.Design(h,l,Math.Max(0,Now-Math.Max(start,layoutStart)),mock?"Midnight Drive":song.Title,mock?"NovaTrack":song.Artist,mock?"1:24 / 3:40":duration>0?(remaining?"-"+Clock(Math.Ceiling(duration-pos)):Clock(pos))+" / "+Clock(duration):"LIVE",mock?.38:duration>0?pos/duration:0,!mock&&paused,GPU,FPS,mock?"Music":BuildDisplay(song).Source,charge.Label);
    }
    int IdleId=>settings.Rotate&&!Testing?(int)(Now/(settings.Seconds*1000)%8):settings.Idle;
    async Task<bool> Modes(Song track){
        bool idle=Testing?trial=="idle":track==null;
        bool blank=Now<offEnd;
        bool night=NightTime&&!InGame&&(!idle||clockOn||Testing);
        if(!blank&&!InGame&&!night&&!Testing&&!Showing&&(idle?!clockOn:settings.Player==0||paused))return false;
        if(!blank&&!Testing&&!night&&!InGame&&!Showing&&view!=0)return false;
        if(!bound||boundView!=0)await Bind(0);
        int id=IdleId;
        string label=blank?"OLED off":InGame?"Gaming":night?"Night":idle?"Idle "+id:settings.Player==0?"Player":"Studio "+settings.Player;
        if(track==last&&!Showing&&noticeAt+3050<Now&&label==screenName&&!Moving&&leaving==null&&active&&Now-sent<(!blank&&!night&&(idle?(id is 1 or 2 or 3||id==7&&settings.Badge?.Frames.Length>1):!InGame||gameLayout>=3)?85:700))return true;
        screenName=label;
        if(last!=track){start=Now;last=track;sent=0;}
        if(track!=null)timeText=duration>0?Clock(Math.Clamp(position+(Now-anchor)*speed/1000d,0,duration))+" / "+Clock(duration):"";
        int[] Frame(int h){
            if(blank)return new int[h*16];
            if(InGame){
                if(gameLayout>=3&&gameLayout-3<settings.Designs.Count)return Oled.Design(h,settings.Designs[gameLayout-3],Now,gameName,stats.Load,RunTime,0,false,GPU,FPS,"Gaming",charge.Label);
                return Oled.GameFrame(h,gameLayout,gameName==""?"Gaming":gameName,RunTime,FPS,stats.Load,stats.Vram,GPU);
            }
            if(night)return Oled.NightFrame(h,idle||song==null?null:Scroll(song.Title,19,Now-start),Now);
            if(idle)return Oled.IdleFrame(h,id,Now,settings,stats,GPU,weather,temp);
            if(settings.Player>0)return Design(h,settings.Player<4?Preset(settings.Player):settings.Designs[settings.Player-4],track==sample);
            double pos=Math.Clamp(position+(Now-anchor)*speed/1000d,0,duration);
            return Oled.Render(h,song?.Title??"Midnight Drive",song?.Artist??"NovaTrack",song==null?"1:24":Clock(pos),song==null?"3:40":duration>0?Clock(duration):"",song==null?.38:duration>0?pos/duration:0,Now-start,paused:paused&&song!=null,cover:Art(h),display:BuildDisplay(track??sample));
        }
        await ShowFrame(Oled.Heights.ToDictionary(h=>$"image-data-128x{h}",Frame));previous=null;return true;
    }
}
static partial class Oled {
    public static int[] NightFrame(int h,string title,long ms)=>Paint(h,g=>{
        Label(g,DateTime.Now.ToString("HH:mm"),0,h/2-(title==null?9:15),15,128,"Consolas",false,true);
        if(title!=null)Label(g,title,0,h/2+2,10,128,"Consolas",false,true);
    });
    public static int[] GameFrame(int h,int id,string name,string clock,string fps,string load,string vram,string gpu)=>Paint(h,g=>{
        Label(g,name,1,0,10,73,"Consolas");Label(g,clock,74,0,10,54,"Consolas");
        Label(g,id==1?clock:id==2?"GPU "+load:fps,0,h/2-11,18,128,"Consolas",true,true);
        Label(g,id==2?fps+"  "+vram:"GPU "+load+"  "+gpu+" "+vram,0,h-12,9,128,"Consolas",false,true);
    });
    public static int[] IdleFrame(int h,int id,long ms,Options o,Stats s,string gpu,string weather,int? temp)=>Paint(h,g=>{
        var time=DateTime.Now;string clock=time.ToString("HH:mm");int m=h/2;
        void Center(string str,int y,int size,string font="Segoe UI")=>Label(g,str,0,y,size,128,font,false,true);
        var r=new Random(517);
        switch(id){
            case 0: Center(clock,m-21,26);Center(time.ToString("ddd · MMM dd",new System.Globalization.CultureInfo(o.English?"en-US":"hu-HU")),m+7,10);break;
            case 1:
                for(int i=0;i<15;i++){var a=ms*.001-i*.18;int d=i==0?4:i<6?2:1;g.FillEllipse(Brushes.White,63+(float)Math.Cos(a)*58,m-1+(float)Math.Sin(a)*(m-3),d,d);}
                Center(clock,m-12,20,"Consolas");break;
            case 2:
                for(int i=0;i<16;i++){
                    int y=(int)((ms/(30+r.Next(55))+r.Next(120))%(h+42));
                    for(int j=0;j<4;j++)Label(g,"01ABC7"[(int)((ms/280+r.Next(60))%6)].ToString(),i*8,y-j*10,9,8,"Consolas");
                }break;
            case 3:
                for(int i=0;i<80;i++){
                    double a=r.NextDouble()*6.28,k=Math.Pow((ms*.00036+r.NextDouble())%1,2);
                    g.FillRectangle(Brushes.White,64+(float)(k*Math.Cos(a)*80),m+(float)(k*Math.Sin(a)*h),k>.65?2:1,1);
                }break;
            case 4:{
                int x=5,y=m-16;
                foreach(char ch in clock){
                    if(ch==':'){if(time.Second%2==0){g.FillRectangle(Brushes.White,x,y+9,4,4);g.FillRectangle(Brushes.White,x,y+21,4,4);}x+=12;continue;}
                    int bits=new[]{63,6,91,79,102,109,125,7,127,111}[ch-'0'];
                    int n=1;foreach(var a in new[]{(3,0,14,3),(17,3,3,12),(17,17,3,12),(3,29,14,3),(0,17,3,12),(0,3,3,12),(3,14,14,3)}){
                        if((bits&n)!=0)g.FillRectangle(Brushes.White,x+a.Item1,y+a.Item2,a.Item3,a.Item4);n*=2;
                    }x+=26;
                }break;
            }case 5:Center(o.City==""?(o.English?"Set city":"Adj meg várost"):o.City,0,11);Center((temp?.ToString()??"—")+"°C",m-11,18);Center(weather,h-12,10);break;
            case 6:Center("CPU "+s.Cpu+"   RAM "+s.Ram,1,11,"Consolas");Center("GPU "+gpu,m-8,14,"Consolas");Center(s.Load+"  "+s.Vram,h-12,10,"Consolas");break;
            case 7:if(o.Badge!=null)Stamp(g,o.Badge,ms,0,0,128,h);else Center(o.Caption,m-11,18);break;
        }
    });
}
