using System.Globalization;
using System.Drawing.Text;
using System.Drawing.Drawing2D;

record Display(string Source,bool Idle);
static partial class Oled {
    static void SourceIcon(Graphics g,string type,int x,int y){
        g.TranslateTransform(x,y);
        var w=Brushes.White;
        if(type=="Spotify"){
            g.FillEllipse(w,0,0,16,16);
            using var black=new Pen(Color.Black,1.6f);
            for(int i=0;i<3;i++)g.DrawBezier(black,3+i,5+i*3,6,3+i*3,10,4+i*3,13-i,6+i*3);
        }else if(type=="YouTube Music"){
            g.DrawEllipse(Pens.White,0,0,15,15);g.DrawEllipse(Pens.White,3,3,9,9);
            g.FillPolygon(w,new[]{new Point(6,5),new Point(6,11),new Point(11,8)});
        }else if(type=="Browser"){
            g.DrawEllipse(Pens.White,0,0,15,15);g.DrawEllipse(Pens.White,4,0,7,15);
            g.DrawLine(Pens.White,1,5,14,5);g.DrawLine(Pens.White,1,10,14,10);
        }else{
            g.FillEllipse(w,0,0,16,16);
            g.FillPolygon(Brushes.Black,new[]{new Point(6,4),new Point(6,12),new Point(12,8)});
        }
        g.ResetTransform();
    }
    static int[] LiveFrame(int h,string title,string artist,string left,string right,double fraction,long elapsed,bool paused,Display d,bool preview){
        using var img=new Bitmap(128,h);
        using var g=Graphics.FromImage(img);
        g.Clear(Color.Black);g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
        var w=Brushes.White;
        using var fmt=(StringFormat)StringFormat.GenericTypographic.Clone();
        fmt.FormatFlags|=StringFormatFlags.NoWrap;
        using var big=new Font("Arial",h==64?15:13,FontStyle.Bold,GraphicsUnit.Pixel);
        using var sub=new Font("Arial",h>=48?12:11,FontStyle.Regular,GraphicsUnit.Pixel);
        using var digits=new Font("Consolas",11,FontStyle.Bold,GraphicsUnit.Pixel);
        int Width(string s,Font f)=>(int)Math.Ceiling(g.MeasureString(s,f,4096,fmt).Width);
        void Center(string s,Font f,int y,int dx=0)=>g.DrawString(s,f,w,(128-Width(s,f))/2+dx,y,fmt);
        void Text(string s,Font f,int x,int y,int width,bool slide=false){
            int extra=Math.Max(0,Width(s,f)-width);
            int shift=Math.Clamp((int)((elapsed/65)%(extra+45))-26,0,extra);
            int entrance=slide?(int)(width*Math.Pow(Math.Max(0,1-elapsed/(f==big?490d:690d)),3)):0;
            g.SetClip(new Rectangle(x,0,width,h));
            g.DrawString(s,f,w,x+entrance-shift,y,fmt);g.ResetClip();
        }
        if(d.Idle){
            var now=DateTime.Now;
            int dx=0,dy=0;
            using var face=new Font("Consolas",h==64?35:h>=48?28:22,FontStyle.Bold,GraphicsUnit.Pixel);
            Center(now.ToString("HH:mm"),face,(h-16-(int)face.Size)/2-2+dy,dx);
            Center(now.ToString("MMM d.  •  ddd",CultureInfo.GetCultureInfo("hu-HU")),sub,h-17+dy,dx);
        }else if(paused){
            double pulse=(1+Math.Cos(Environment.TickCount64*Math.PI/1400))/2;
            int r=(int)((h-18)*.39+pulse*3),cy=(h-16)/2;
            g.DrawEllipse(Pens.White,64-r,cy-r,r*2,r*2);
            int width=Math.Max(2,r/4);
            foreach(int x in new[]{64-width-2,66})g.FillRectangle(w,x,cy-r/2,width,r);
            Text(title,sub,Math.Max(2,(128-Width(title,sub))/2),h-15,124);
        }else{
            SourceIcon(g,d.Source,3,h==64?9:h>=48?7:5);
            Text(title,big,24,h==64?2:0,102,true);
            Text(artist,sub,24,h==64?21:h>=48?16:14,102,true);
            int bottom=h-13;
            if(right=="")left="--:--";
            g.DrawString(left,digits,w,2,bottom,fmt);
            g.DrawString(right,digits,w,126-Width(right,digits),bottom,fmt);
            bool full=h>=60;
            int a=full?3:Width(left,digits)+6,b=full?124:122-Width(right,digits);
            int y=full?h-21:h-7;
            if(right.Length>0&&b-a>6){
                int marker=a+2+(int)((b-a-4)*Math.Clamp(fraction,0,1));
                g.FillRectangle(w,a,y,b-a+1,1);
                g.FillRectangle(w,a,y-1,marker-a,3);
                g.FillEllipse(w,marker-3,y-3,7,7);
                g.FillRectangle(Brushes.Black,marker-1,y-1,3,3);
            }
        }
        return Pack(img,preview);
    }
}
