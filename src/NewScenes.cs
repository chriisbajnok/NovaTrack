using System.Drawing.Drawing2D;
static partial class Oled {
    static void AlternateLaunch(Graphics g,int h,long age,string name,int scene){
        double t=age/1000d;
        int mid=h/2;
        static double U(double f)=>Math.Clamp(f,0,1);
        static double S(double f)=>U(f)*U(f)*(3-2*U(f));
        var rng=new Random(122);
        void PointAt(double x,double y)=>g.FillRectangle(Brushes.White,(int)Math.Round(x),(int)Math.Round(y),1,1);
        double show=S((t-1.6)/1.65),end=S((t-6.1)/1.48);
        var pixels=Logo(name,h);
        if(scene==1){
            for(int i=0;i<100;i++){
                double angle=rng.NextDouble()*Math.Tau;
                double cycle=(rng.NextDouble()+t*.53)%1;
                double radius=3+cycle*cycle*79;
                for(int j=0;j<=cycle*cycle*12;j++){
                    double x=64+Math.Cos(angle)*(radius+j),y=mid+.65*Math.Sin(angle)*(radius+j);
                    if(Math.Abs(y-mid)<(show-end)*Math.Min(18,mid-3)&&Math.Abs(x-64)<57)continue;
                    PointAt(x,y);
                }
            }
            if(t<1.6)Identity.Mark(g,56,mid-6);
            foreach(var p in pixels){
                double k=show+end*4;
                if(k>0)PointAt(64+(p.X-64)*k,mid+(p.Y-mid)*k);
            }
            if(t>=3.2&&t<6.4){
                int edge=(int)(52*S((t-3.2)/.52)*(1-S((t-5.8)/.6)));
                int y=mid+Math.Min(mid-3,18);
                g.DrawLine(Pens.White,64-edge,y,64+edge,y);
            }
        }else{
            for(int i=0;i<43;i++){
                int x=i*3;
                double v=17+rng.NextDouble()*36,offset=rng.NextDouble()*(h+20);
                int y=(int)((v*t+offset)%(h+20))-10;
                if(x>6&&x<122&&t>1.45+x*.013&&t<5.7+x*.012)continue;
                for(int j=0;j<12;j++)if(j<3||j%3==0)PointAt(x,y-j);
            }
            foreach(var p in pixels){
                double delay=p.X*.011;
                double fall=1-S((t-1.2-delay)/.88);
                double leave=S((t-5.5-delay)/.94);
                PointAt(p.X,p.Y+(leave-fall)*(h+5));
            }
            if(t>3.32&&t<5.8){
                int x=(int)(10+108*S((t-3.32)/2.48));
                int y=h-4;
                g.DrawLine(Pens.White,Math.Max(8,x-25),y,x,y);
                PointAt(x,y-1);PointAt(x,y+1);
            }
        }
    }
}
