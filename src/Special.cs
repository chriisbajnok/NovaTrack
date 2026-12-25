using System.Drawing.Text;
using System.Drawing.Drawing2D;

static partial class Oled {
    public static int[] Special(int h,long elapsed,string name,int? temperature,bool preview=false,int scene=0){
        using var img=new Bitmap(128,h);
        using var g=Graphics.FromImage(img);
        g.Clear(Color.Black);g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
        var white=Brushes.White;
        void Center(string s,int px,int y,int x=64){
            using var font=new Font("Arial",px,FontStyle.Bold,GraphicsUnit.Pixel);
            var fmt=StringFormat.GenericTypographic;
            int width=(int)g.MeasureString(s,font,1024,fmt).Width;
            if(width>121&&px>9){Center(s,px-1,y,x);return;}
            g.DrawString(s,font,white,x-width/2,y,fmt);
        }
        if(elapsed>=0){
            if(scene==0)Launch(g,h,elapsed,name);else AlternateLaunch(g,h,elapsed,name,scene);
        }else{
            int mid=h/2-1;
            Center("GPU",13,mid-10,23);
            Center("NVIDIA",9,mid+4,23);
            g.DrawLine(Pens.White,47,mid-10,47,mid+12);
            Center(Readings.Degrees(temperature),h>=52?24:20,mid-(h>=52?14:11),87);
            if(h>=52){
                for(int i=0;i<24;i++){
                    int height=i*100<temperature*24?4:1;
                    g.FillRectangle(white,5+i*5,h-6-height,3,height);
                }
            }
        }
        return Pack(img,preview);
    }
    public static int[] Shift(int[] bits,int dx,int dy){
        if(dx==0&&dy==0)return bits;
        int[] result=new int[bits.Length];
        for(int i=0;i<bits.Length;i++){
            int p=i+dy*16;
            if(p<0||p>=bits.Length)continue;
            int x=i%16;
            result[p]=dx==0?bits[i]:dx>0?(bits[i]>>1)|((x==0?0:bits[i-1]&1)<<7):
                ((bits[i]<<1)&255)|(x==15?0:bits[i+1]>>7);
        }
        return result;
    }
}
