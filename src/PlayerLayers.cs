using System.Drawing.Drawing2D;

static partial class Oled {
    static bool PlayerLayer(Graphics g,Layer l,int h,long ms,string title,string artist,string time,double progress,bool paused,string source){
        int top=l.Y*h/64, height=Math.Max(1,Math.Min(h,(l.Y+l.Size)*h/64)-top);
        int width=Math.Min(l.Width,128-l.X);
        var area=new Rectangle(l.X,top,width,height);
        if(l.Style=="disc"){
            if(l.Text!="◎")return false;
            int r=(Math.Min(width,height)-1)/2;
            if(r<3)return true;
            int x=l.X+width/2,y=top+height/2;
            g.DrawEllipse(Pens.White,x-r,y-r,2*r,2*r);
            int inner=r-3;
            if(inner>3)g.DrawEllipse(Pens.White,x-inner,y-inner,2*inner,2*inner);
            int hub=Math.Max(2,r/3);
            g.FillEllipse(Brushes.White,x-hub,y-hub,2*hub+1,2*hub+1);
            g.FillRectangle(Brushes.Black,x-1,y-1,3,3);
            float a=paused?0:ms%6000*.06f;
            if(r>=10)foreach(var angle in new[]{a,a+180})g.DrawArc(Pens.White,x-r+5,y-r+5,2*r-10,2*r-10,angle,52);
            return true;
        }
        if(l.Style=="track"){
            if(time=="LIVE")return true;
            int mid=top+height/2;
            g.FillRectangle(Brushes.White,l.X,mid,width,1);
            int fill=(int)Math.Round(width*Math.Clamp(progress,0,1));
            if(fill>0)g.FillRectangle(Brushes.White,l.X,top,fill,height);
            return true;
        }
        string text=l.Type switch{
            "source"=>source,"clock"=>DateTime.Now.ToString("HH:mm"),"time"=>time,"title"=>title,
            "artist"=>artist=="Playback"?"":artist,_=>l.Text
        };
        if(string.IsNullOrEmpty(text))return true;
        string face=l.Font=="Mono"?"Consolas":l.Font=="Retro"?"Courier New":"Arial";
        var style=l.Font=="Bold"?FontStyle.Bold:FontStyle.Regular;
        int maximum=Math.Max(l.Type=="title"?11:10,(int)(height*.88));
        int minimum=Math.Min(maximum,l.Type=="title"?12:10);
        using var fmt=new StringFormat(StringFormat.GenericTypographic){FormatFlags=StringFormatFlags.NoWrap};
        for(int size=maximum;size>=minimum;size--){
            using var font=new Font(face,size,style,GraphicsUnit.Pixel);
            int Measure()=>(int)Math.Ceiling(g.MeasureString(text,font,8192,fmt).Width);
            int w=Measure();
            if(w>width-1&&l.Type=="time"){text=text.Replace(" ","");w=Measure();}
            if(size>minimum&&w>width-1)continue;
            int extra=w-width+1;
            int offset=extra<=0?l.Style=="center"?(width-w)/2:l.Style=="right"?width-w:0:
                -(int)Math.Clamp(ms/75%(extra+52)-30,0,extra);
            g.SetClip(area);
            g.DrawString(text,font,Brushes.White,l.X+offset,top+(height-(int)Math.Ceiling(font.GetHeight(g)))/2,fmt);
            g.ResetClip();
            break;
        }
        return true;
    }
}
