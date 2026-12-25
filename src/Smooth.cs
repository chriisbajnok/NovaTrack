partial class Nova {
    Dictionary<string,int[]> previousScreen,leaving;
    string displayed="";
    long switched;
    bool Moving=>leaving!=null&&Now-switched<390;
    void SmoothChange(Dictionary<string,int[]> images){
        if(displayed!=screenName){
            switched=Now;
            leaving=previewPixels!=null&&skipIntro?previousScreen:null;
            displayed=screenName;
        }
        previousScreen=new(images);
        if(!Moving){leaving=null;return;}
        double u=Math.Clamp((Now-switched)/390d,0,1);
        foreach(int h in Oled.Heights){
            string key=$"image-data-128x{h}";
            var old=leaving[key];var next=images[key];
            int lines=(int)(h*u*u*(3-2*u)),bytes=lines*16;
            int[] mixed=new int[next.Length];
            Array.Copy(old,bytes,mixed,0,old.Length-bytes);
            Array.Copy(next,0,mixed,old.Length-bytes,bytes);
            images[key]=mixed;
        }
    }
}
