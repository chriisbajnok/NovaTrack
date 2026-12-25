using System.Drawing.Text;
static partial class Oled {
    public const int IntroMs=7600;
    static readonly Dictionary<int,(string Name,Point[] Pixels)> logos=new();
    static Point[] Logo(string name,int h){
        if(logos.TryGetValue(h,out var old)&&old.Name==name)return old.Pixels;
        using var mask=new Bitmap(128,h);
        using var g=Graphics.FromImage(mask);
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
        for(int size=Math.Min(38,h-9);size>=8;size--){
            using var font=new Font("Segoe UI",size,FontStyle.Bold|FontStyle.Italic,GraphicsUnit.Pixel);
            if(g.MeasureString(name,font,1024,fmt).Width>101&&size>8)continue;
            g.DrawString(name,font,Brushes.White,new PointF(63,h/2),fmt);
            break;
        }
        var dots=new List<Point>();
        for(int y=0;y<h;y++)for(int x=0;x<128;x++)if(mask.GetPixel(x,y).A>115)dots.Add(new(x,y));
        if(dots.Count==0)return Array.Empty<Point>();
        int dx=(127-dots.Min(p=>p.X)-dots.Max(p=>p.X))/2;
        int dy=(h-1-dots.Min(p=>p.Y)-dots.Max(p=>p.Y))/2;
        var pixels=dots.Select(p=>new Point(p.X+dx,p.Y+dy)).ToArray();
        logos[h]=(name,pixels);
        return pixels;
    }
    static void Launch(Graphics g,int h,long ms,string name){
        double t=ms/1000d;
        int cy=h/2;
        static double Unit(double x)=>Math.Clamp(x,0,1);
        static double Ease(double x){x=Unit(x);return x*x*(3-2*x);}
        void Dot(double x,double y,int r=0)=>g.FillRectangle(Brushes.White,(int)Math.Round(x)-r,(int)Math.Round(y)-r,1+2*r,1+2*r);
        void Star(double x,double y,int size){
            Dot(x,y);
            for(int j=1;j<=size;j++){
                Dot(x+j,y);Dot(x-j,y);Dot(x,y+j);Dot(x,y-j);
                if(j<=size/3)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Dot(x+a*j,y+b*j);
            }
        }
        var rand=new Random(407);
        for(int i=0;i<54;i++){
            double x=rand.NextDouble()*150, y=rand.NextDouble()*h;
            double v=rand.NextDouble();
            x=(x+150-((t*3+Ease((t-1.6)/1.3)*45)*(.2+v)))%150;
            if(t<.04*i||t>7.38-i*.009)continue;
            if(t>2.65&&Math.Abs(y-cy)<17&&x>7&&x<121)continue;
            if(Math.Sin(t*3+i*37)>.975&&v>.72)Star(x,y,2);else Dot(x,y);
        }
        if(t<2.8){
            double r=(2+(h*.235-2)*Ease((t-.35)/.92))*(1-Ease((t-2.03)/.73));
            double spin=t*4.5;
            for(int i=0;i<2;i++){
                for(int j=0;j<68;j++){
                    double a=spin+i*Math.PI-j*.037;
                    if(j>55&&j%3!=0)continue;
                    double radius=r*(1+j*.003);
                    Dot(64+Math.Cos(a)*radius,cy+Math.Sin(a)*radius,j<4?1:0);
                }
            }
            double span=60*(1-Ease(t/.85))+r*2.35;
            for(int i=-1;i<=1;i+=2){
                double tail=Math.Min(20,span*.48);
                for(int j=0;j<tail;j++)Dot(64+i*(span+j),cy-i*(span+j)*.23);
                Star(64+i*span,cy-i*span*.23,3);
            }
            if(t>.85&&t<2.4){
                for(int j=0;j<200;j++){
                    double a=j*Math.PI/100;
                    double x=2.35*r*Math.Cos(a),y=.36*r*Math.Sin(a)-x*.23;
                    if(Math.Sin(a)>0||x*x+y*y>r*r*1.35)Dot(64+x,cy+y);
                }
            }
            if(t>=1.15&&t<2.1){
                g.FillEllipse(Brushes.Black,54,cy-9,20,18);
                Identity.Mark(g,56,cy-6);
            }else Star(64,cy,1+(int)(5*Ease((t-2.1)/.4)));
        }
        if(t>=2.45){
            double reveal=Ease((t-2.45)/1.22),outro=Ease((t-6.48)/.88);
            foreach(var p in Logo(name,h)){
                double seed=((p.X*37+p.Y*71)%97)/97d;
                double f=Ease((reveal-.26*seed)/.74);
                double exit=Ease((outro-.20*seed)/.8);
                double x=64+(p.X-64)*f;
                double y=cy+(p.Y-cy)*f;
                x+=(seed-.5)*Math.Sin(f*Math.PI)*56;
                y+=(seed-.5)*Math.Sin(f*Math.PI)*h;
                y=cy+(y-cy)*(1-exit);
                x=64+(x-64)*(1-Ease((t-7.15)/.4));
                if(t<7.55)Dot(x,y);
            }
            double sweep=Ease((t-3.52)/1.05);
            if(t>=3.52&&t<4.57)Star(10+sweep*108,cy-Math.Min(cy-4,19)-2*Math.Sin(sweep*Math.PI),h>=52?4:2);
            if(t>=3.6&&t<6.85){
                double a=Ease((t-3.6)/.65)*(1-Ease((t-6.38)/.47));
                for(int i=-1;i<=1;i+=2)Star(64+i*56,cy,(int)(a*(3.8+1.2*Math.Sin(4*t+i))));
                int line=(int)(a*35);
                for(int j=-line;j<=line;j++)Dot(64+j,cy+Math.Min(18,cy-4));
            }
        }
    }
}
