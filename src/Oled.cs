using System.Drawing.Text;
using System.Drawing.Drawing2D;

static partial class Oled {
    public static readonly int[] Heights={64,52,48,40};
    public static object Handler(int height)=>new Dictionary<string,object>{
        {"device-type",$"screened-128x{height}"},{"zone","one"},{"mode","screen"},
        {"datas",new[]{new Dictionary<string,object>{{"has-text",false},{"image-data",new int[16*height]}}}}
    };
    public static int[] Render(int h,string title,string artist,string left,string right,double fraction,long elapsed,bool preview=false,bool paused=false,Bitmap cover=null,Display display=null){
        display??=new Display("Lejátszó",false);
        if(cover==null||display.Idle||paused)return LiveFrame(h,title,artist,left,right,fraction,elapsed,paused,display,preview);
        using var bmp=new Bitmap(128,h);
        using var g=Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
        var white=Brushes.White;
        bool tall=h>=60;
        bool large=cover?.Width==h;
        int inset=large?h+4:2;
        using var headline=new Font("Arial",large?13:tall?16:13,FontStyle.Bold,GraphicsUnit.Pixel);
        using var sub=new Font("Arial",h>=48?12:11,FontStyle.Regular,GraphicsUnit.Pixel);
        using var digits=new Font("Consolas",11,FontStyle.Bold,GraphicsUnit.Pixel);
        using var format=(StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags|=StringFormatFlags.NoWrap;
        int Width(string s,Font f)=>(int)Math.Ceiling(g.MeasureString(s,f,10000,format).Width);
        void Row(string s,Font font,int x,int y){
            int span=126-x;
            int extra=Math.Max(0,Width(s,font)-span);
            int shift=Math.Clamp((int)((elapsed/80)%(extra+42))-22,0,extra);
            g.SetClip(new Rectangle(x,0,span,h));
            g.DrawString(s,font,white,x-shift,y,format);
            g.ResetClip();
        }
        if(cover!=null){
            int size=cover.Width;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImageUnscaled(cover,large?0:1,large?0:1);
            g.PixelOffsetMode=PixelOffsetMode.Default;
            Row(title,headline,size+5,tall?3:0);
            Row(artist,sub,size+5,tall?22:h>=48?15:13);
        }
        if(right.Length==0){left="--:--";right="";}
        int rightX=126-Width(right,digits);
        if(rightX<inset+Width(left,digits)+2)right="";
        g.DrawString(left,digits,white,inset,h-14,format);
        g.DrawString(right,digits,white,rightX,h-14,format);
        int a=inset,b=125,y=h-20;
        if(h<60&&(!large||h<52)){a=inset+4+Width(left,digits);b=rightX-5;y=h-8;}
        if(b>a+6 && left!="--:--" && (right.Length!=0||y==h-20)){
            int marker=a+2+(int)Math.Round((b-a-4)*fraction);
            for(int x=a;x<=b;x+=3)g.FillRectangle(white,x,y,1,1);
            g.FillRectangle(white,a,y-1,marker-a,3);
            g.FillEllipse(white,marker-3,y-3,7,7);
            g.FillRectangle(Brushes.Black,marker-1,y-1,3,3);
        }
        return Pack(bmp,preview);
    }
    static int[] Pack(Bitmap bmp,bool preview){
        int h=bmp.Height;
        var data=new int[16*h];
        var locked=bmp.LockBits(new Rectangle(0,0,128,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try{
            var line=new byte[512];
            for(int row=0;row<h;row++){
                System.Runtime.InteropServices.Marshal.Copy(locked.Scan0+row*locked.Stride,line,0,512);
                for(int x=0;x<128;x++)if(line[4*x+2]>=128)data[row*16+x/8]|=128>>(x%8);
            }
        }finally{bmp.UnlockBits(locked);}
        if(preview){
            using var big=new Bitmap(768,h*6);
            using var canvas=Graphics.FromImage(big);
            canvas.InterpolationMode=InterpolationMode.NearestNeighbor;
            canvas.PixelOffsetMode=PixelOffsetMode.Half;
            canvas.DrawImage(bmp,0,0,768,h*6);
            big.Save($"preview-{h}.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        return data;
    }
}








