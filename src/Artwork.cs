using Windows.Storage.Streams;
using System.Drawing.Drawing2D;

partial class Nova {
    string artworkKey;
    Dictionary<int,Bitmap> cover;
    bool largeArt=!File.Exists(Path.Combine(AppContext.BaseDirectory,"small-cover.txt"));
    void ClearArt(){
        if(cover!=null)foreach(var image in cover.Values)image.Dispose();
        cover=null;
    }
    Bitmap Art(int h)=>showCover&&cover!=null?cover.GetValueOrDefault(largeArt?h:h>=60?38:h-15):null;
    static Bitmap ScaleArt(Image img,int n){
        int side=Math.Min(img.Width,img.Height);
        using var small=new Bitmap(n,n);
        using(var g=Graphics.FromImage(small)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            using var attr=new System.Drawing.Imaging.ImageAttributes();
            attr.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(img,new Rectangle(0,0,n,n),(img.Width-side)/2,(img.Height-side)/2,side,side,GraphicsUnit.Pixel,attr);
        }
        var lum=new double[n*n];
        for(int i=0;i<lum.Length;i++){
            var c=small.GetPixel(i%n,i/n);
            lum[i]=.299*c.R+.587*c.G+.114*c.B;
        }
        var sorted=lum.Order().ToArray();
        int tail=lum.Length/50;
        double low=sorted[tail],high=sorted[^(tail+1)];
        if(high-low<12)return null;
        var pixels=new double[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int i=y*n+x;
            double mean=0;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                mean+=lum[Math.Clamp(y+dy,0,n-1)*n+Math.Clamp(x+dx,0,n-1)]/9;
            pixels[i]=Math.Clamp(((lum[i]+.65*(lum[i]-mean)-low)/(high-low)-.5)*1.12+.5,0,1);
        }
        // Serpentine Atkinson dithering keeps edges sharp and limits midtone noise.
        for(int y=0;y<n;y++){
            int dir=y%2==0?1:-1;
            for(int x=dir==1?0:n-1;x>=0&&x<n;x+=dir){
                int i=y*n+x;
                bool white=pixels[i]>=.5;
                small.SetPixel(x,y,white?Color.White:Color.Black);
                double e=(pixels[i]-(white?1:0))/8;
                void Add(int a,int b){if(a>=0&&a<n&&b<n)pixels[b*n+a]+=e;}
                Add(x+dir,y);Add(x+2*dir,y);Add(x-1,y+1);Add(x,y+1);Add(x+1,y+1);Add(x,y+2);
            }
        }
        return new Bitmap(small);
    }
    long nextCover;
    bool showCover=!File.Exists(Path.Combine(AppContext.BaseDirectory,"hide-cover.txt"));
    async Task Artwork(string key,IRandomAccessStreamReference thumbnail){
        if(artworkKey!=key){
            artworkKey=key; ClearArt();nextCover=0;
        }
        if(!showCover||thumbnail==null||Now<nextCover)return;
        nextCover=Now+5000;
        try{
            using var stream=await thumbnail.OpenReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            if(stream.Size==0||stream.Size>16000000)return;
            using var input=stream.AsStreamForRead();
            using var img=Image.FromStream(input);
            int side=Math.Min(img.Width,img.Height);
            if(side<8||Math.Max(img.Width,img.Height)>8192)return;
            ClearArt();
            cover=new();
            foreach(int n in Oled.Heights.Concat(new[]{38,37,33,25})){
                var art=ScaleArt(img,n);
                if(art!=null)cover[n]=art;
            }
            if(cover.Count==0){cover=null;return;}            nextCover=Now+60000;
        }catch{ /* Keep the standard player layout if the thumbnail is unavailable. */ }
    }
}

