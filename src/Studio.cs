using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text.Json;
record Layer(string Type,string Text,int X,int Y,int Width,int Size,string Font,string Style=null);
record Layout(string Name,List<Layer> Layers,Clip Image=null);
record Clip(byte[][] Frames,int[] Ends){
    public int Select(long ms)=>Array.FindIndex(Ends,t=>t>ms%Ends[^1]);
    static readonly int[] Thresholds={65,157,205,109};
    public static Clip Load(string path){
        if(new FileInfo(path).Length>12000000)throw new IOException();
        using var img=Image.FromFile(path);
        if((long)img.Width*img.Height>16000000)throw new IOException();
        var anim=img.FrameDimensionsList.Contains(FrameDimension.Time.Guid);
        int n=anim?img.GetFrameCount(FrameDimension.Time):1;
        if(n>300||(long)n*img.Height*img.Width>250000000)throw new IOException();
        var delays=anim&&img.PropertyIdList.Contains(0x5100)?img.GetPropertyItem(0x5100).Value:null;
        var frames=new byte[n][];var ends=new int[n];
        for(int i=0;i<n;i++){
            if(anim)img.SelectActiveFrame(FrameDimension.Time,i);
            ends[i]=(i>0?ends[i-1]:0)+Math.Clamp(delays!=null&&delays.Length>=4*i+4?BitConverter.ToInt32(delays,i*4)*10:100,40,10000);
            using var b=new Bitmap(128,64);
            using(var g=Graphics.FromImage(b)){
                float r=Math.Min(128f/img.Width,64f/img.Height);
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(img,64-img.Width*r/2,32-img.Height*r/2,img.Width*r,img.Height*r);
            }
            var f=frames[i]=new byte[1024];
            for(int y=0;y<64;y++)for(int x=0;x<128;x++){
                var c=b.GetPixel(x,y);
                if((c.R*.3+c.G*.59+c.B*.11)*c.A/255>Thresholds[(x%2)+2*(y%2)])f[y*16+x/8]|=(byte)(128>>(x%8));
            }
        }
        return new(frames,ends);
    }
}
partial class Options : System.Text.Json.Serialization.IJsonOnDeserialized {
    public bool Island{get;set;}=true;
    // Older files use Bluetooth for both connection events.
    public bool Bluetooth{get;set;}=true;
    bool? disconnected;
    void System.Text.Json.Serialization.IJsonOnDeserialized.OnDeserialized(){disconnected??=Bluetooth;}
    public bool BtDisconnected{get=>disconnected??Bluetooth;set=>disconnected=value;}
    public bool AlertPause{get;set;}=true;
    public bool AlertResume{get;set;}=true;


    public bool Night{get;set;}=false;
    public int From{get;set;}=23;
    public int To{get;set;}=7;
    public int Idle{get;set;}
    public int Seconds{get;set;}=30;
    public int Length{get;set;}=7600;
    public bool Shuffle{get;set;}
    public bool Motion{get;set;}=true;
    public bool MiniTop{get;set;}=true;
    public bool Neon{get;set;}=true;
    public int Accent{get;set;}
    public bool English{get;set;}=true;
    public bool Updates{get;set;}
    public bool Gaming{get;set;}=true;
    public bool Quiet{get;set;}=true;
    public string City{get;set;}="";
    public string Caption{get;set;}="NovaTrack";
    public string Key{get;set;}="G";
    public string Action{get;set;}="gpu";
    public Dictionary<string,int> Games{get;set;}=new(){{"cs2",0},{"valorant-win64-shipping",1},{"FortniteClient-Win64-Shipping",0}};
    public int Player{get;set;}
    public Clip Boot{get;set;}
    public Clip Badge{get;set;}
    public List<Layout> Designs{get;set;}=new();
    public List<string> Stars{get;set;}=new();
    public void Validate(){
        void Check(bool good){if(!good)throw new InvalidDataException();}
        void Media(Clip c){
            if(c==null)return;
            Check(c.Frames.Length is >0 and <=300&&c.Frames.All(f=>f.Length==1024)&&c.Ends.Length==c.Frames.Length);
            int last=0;foreach(var e in c.Ends){Check(e>last);last=e;}
        }
        Check(Scene!=9||Boot!=null);
        Check(Action is "gpu" or "panel" or "play" or "next" or "idle" or "star" or "off");
        Check(Games.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count()==Games.Count);
        Check(Idle is >=0 and <=7&&Scene is >=0 and <=9&&Length is >=1000 and <=30000&&Seconds is >=5 and <=3600&&Accent is >=0 and <=4&&From is >=0 and <=23&&To is >=0 and <=23);
        Check(!string.IsNullOrWhiteSpace(Name)&&Name.Length is >0 and <=24&&Caption.Length<=64&&City.Length<=80&&Key.Length==1&&char.IsAsciiLetterUpper(Key[0])&&Games.Count<=100&&Games.All(p=>!string.IsNullOrWhiteSpace(p.Key)&&p.Key.Length is >0 and <128&&p.Value>=0&&p.Value<3+Designs.Count));
        Check(Stars.Count<=500&&Stars.All(s=>s.Length<=512)&&Designs.Count<=24&&Player>=0&&Player<4+Designs.Count);
        Check(Icons.Count<=48&&Icons.All(PixelIcon));
        Media(Boot);Media(Badge);
        foreach(var d in Designs){
            Check(d.Name.Length is >0 and <=40&&d.Layers.Count<=20);Media(d.Image);
            foreach(var l in d.Layers)Check(l.X is >=0 and <128&&l.Y is >=0 and <64&&l.Width is >0 and <=128&&l.Size is >=4 and <=64&&l.Text.Length<=100&&l.Font!=null&&l.Type!=null);
        }
    }
}
static partial class Oled {
    static void Label(Graphics g,string s,float x,float y,float size,int width=128,string face="Segoe UI",bool bold=false,bool center=false){
        using var f=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter,Alignment=center?StringAlignment.Center:StringAlignment.Near};
        g.DrawString(s,f,Brushes.White,new RectangleF(x,y,width,90),fmt);
    }
    static int[] Paint(int h,Action<Graphics> draw){
        using var b=new Bitmap(128,h);using(var g=Graphics.FromImage(b)){
            g.Clear(Color.Black);g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;draw(g);
        }
        return Pack(b,false);
    }
    static void Stamp(Graphics g,Clip clip,long ms,int x,int y,int w,int h){
        if(clip==null)return;
        var f=clip.Frames[clip.Select(ms)];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            int u=i*128/w;
            if((f[j*64/h*16+u/8]&(128>>(u%8)))!=0)g.FillRectangle(Brushes.White,x+i,y+j,1,1);
        }
    }
    public static int[] Design(int h,Layout layout,long ms,string title,string artist,string time,double progress,bool paused,string gpu,string fps,string source,string battery="—"){
        return Paint(h,g=>{
            foreach(var l in layout.Layers){
                int y=l.Y*h/64,size=Math.Max(3,l.Size*h/64);
                if(l.Type=="icon"&&l.Style=="pixel"&&Options.PixelIcon(l.Text)){
                    int d=Math.Min(l.Width,size);
                    var bytes=Convert.FromHexString(l.Text);
                    for(int j=0;j<d;j++)for(int i=0;i<d;i++){
                        int bit=(j*16/d)*16+i*16/d;
                        if((bytes[bit/8]&(128>>(bit%8)))!=0)
                            g.FillRectangle(Brushes.White,l.X+(l.Width-d)/2+i,y+(size-d)/2+j,1,1);
                    }
                    continue;
                }
                if(l.Style!=null&&PlayerLayer(g,l,h,ms,title,artist,time,progress,paused,source))continue;
                if(l.Type=="image"){Stamp(g,layout.Image,ms,l.X,y,l.Width,size);continue;}
                if(l.Type=="bar"){
                    g.DrawLine(Pens.White,l.X,y+size/2,l.X+l.Width-1,y+size/2);
                    g.FillRectangle(Brushes.White,l.X,y,(int)(l.Width*progress),size);continue;
                }
                var text=l.Type switch{"battery"=>battery,"title"=>title,"artist"=>artist,"time"=>time,"clock"=>DateTime.Now.ToString("HH:mm"),"gpu"=>gpu,"fps"=>fps,"source"=>source,"icon"=>paused?"Ⅱ":l.Text,_=>l.Text};
                string face=l.Type=="icon"?"Segoe UI Symbol":l.Font=="Mono"?"Consolas":l.Font=="Retro"?"Courier New":"Segoe UI";
                if(l.Type is "title" or "artist" or "text"){
                    using var font=new Font(face,Math.Max(7,size),l.Font=="Bold"?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                    using var fmt=new StringFormat(StringFormat.GenericTypographic){FormatFlags=StringFormatFlags.NoWrap};
                    int extra=Math.Max(0,(int)Math.Ceiling(g.MeasureString(text,font,8192,fmt).Width)-l.Width);
                    int shift=Math.Clamp((int)(ms/70%(extra+45))-26,0,extra);
                    g.SetClip(new Rectangle(l.X,y,l.Width,h-y));
                    g.DrawString(text,font,Brushes.White,l.X-shift,y,fmt);g.ResetClip();
                }else Label(g,text,l.X,y,Math.Max(7,size),l.Width,face,l.Font=="Bold");
            }
        });
    }
    public static int[] BootFrame(int h,long ms,Options o,int scene,int? gpu){
        double t=Math.Clamp((double)ms/o.Length,0,1);
        if(scene<3||scene==9&&o.Boot==null)return Special(h,(long)(t*IntroMs),o.Name,gpu,false,scene==9?0:scene);
        return Paint(h,g=>{
            double p=Math.Min(1,t*1.35),q=1-p;
            if(scene==9){Stamp(g,o.Boot,ms,0,0,128,h);return;}
            if(scene==6){
                Label(g,"> NOVATRACK / BIOS",3,1,10,124,"Consolas");
                Label(g,"> "+o.Name[..(int)(o.Name.Length*p)]+(ms%500<250?"_":""),3,h/2-9,15,124,"Consolas",true);
                Label(g,p<1?"> INIT "+(int)(p*100)+"%":"> READY",3,h-12,10,124,"Consolas");return;
            }
            var dots=Logo(o.Name,h);
            var rng=new Random((int)(ms/70));
            int[] skew=Enumerable.Range(0,h).Select(_=>rng.Next(-25,26)).ToArray();
            int edge=(int)(128*p);
            for(int i=0;i<dots.Length;i++){
                var a=dots[i];double x=a.X,y=a.Y;
                if(scene==3){x+=skew[a.Y/3]*q;if(rng.NextDouble()<q*.6)continue;}
                if(scene==4){
                    double angle=Math.Atan2(y-h/2,x-64)+q*8,r=Math.Sqrt(Math.Pow(x-64,2)+Math.Pow(y-h/2,2))*p+q*(i%19);
                    x=64+Math.Cos(angle)*r;y=h/2+Math.Sin(angle)*r;
                }
                if(scene==5&&x>edge||scene==8&&x+Math.Sin(y*.3)*3>edge)continue;
                if(scene==7){x+=(i*73%149-74)*q;y+=(i*41%103-51)*q;}
                g.FillRectangle(Brushes.White,(int)x,(int)y,1,1);
            }
            if(scene==5&&p<1){int x=edge;for(int y=0;y<h;y+=4){int next=edge+rng.Next(-7,8);g.DrawLine(Pens.White,x,y,next,y+4);x=next;}}
            if(scene==8)for(int x=10;x<Math.Min(118,edge);x++)g.FillRectangle(Brushes.White,x,h-5+(int)(2*Math.Sin(x*.07)),1,1);
            if(scene==4&&p<1)g.DrawEllipse(Pens.White,64-(int)(64*q),h/2-(int)(24*q),(int)(128*q)+1,(int)(48*q)+1);
        });
    }
    public static void Pill(int[] data,int h,string text,long age){
        double p=Math.Clamp(Math.Min(age,2800-age)/300d,0,1);p=p*p*(3-2*p);
        int width=12+(int)(110*p),left=64-width/2,top=(int)(-18*(1-p));
        var bits=Paint(h,g=>{
            g.DrawRoundedRectangle(Pens.White,new Rectangle(left,top,width,16),new Size(8,8));
            if(p>.85){
                using var font=new Font("Segoe UI",10,FontStyle.Bold,GraphicsUnit.Pixel);
                using var fmt=new StringFormat(StringFormat.GenericTypographic){FormatFlags=StringFormatFlags.NoWrap};
                int w=(int)Math.Ceiling(g.MeasureString(text,font,8192,fmt).Width);
                int extra=w-width+10;
                if(extra<=0)Label(g,text,left+5,top+1,10,width-9,"Segoe UI",true,true);
                else{
                    g.SetClip(new Rectangle(left+5,top+1,width-9,15));
                    g.DrawString(text,font,Brushes.White,left+5-(int)(extra*Math.Clamp((age-650)/1500d,0,1)),top+1,fmt);
                }
            }
        });
        for(int y=0;y<=top+16;y++)for(int x=left;x<=left+width;x++){
            int k=Math.Min(y-top,16-y+top);
            if(k<4&&Math.Min(x-left,left+width-x)<4-k)continue;
            int idx=16*y+x/8,mask=128>>(x%8);
            data[idx]=(data[idx]&~mask)|(bits[idx]&mask);
        }
    }
}
