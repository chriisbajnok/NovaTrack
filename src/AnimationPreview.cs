using System.Drawing.Imaging;

// Render previews directly from the same one-bit frames sent to GameSense.
partial class Nova {
    static void AnimationPreview(int scene,string path){
        const int zoom=3, width=128*zoom,height=64*zoom;
        var options=new Options{Name="NovaTrack",Length=4000};
        using(var file=new BinaryWriter(File.Create(path))){
            file.Write("GIF89a"u8);
            file.Write((ushort)width);file.Write((ushort)height);
            file.Write(new byte[]{0x80,0,0, 0,0,0, 255,255,255});
            file.Write(new byte[]{0x21,0xff,11});
            file.Write("NETSCAPE2.0"u8);
            file.Write(new byte[]{3,1,0,0,0});
            using var frame=new Bitmap(width,height,PixelFormat.Format1bppIndexed);
            var pixels=new byte[width*height/8];
            for(int ms=0;ms<options.Length;ms+=50){
                var data=Oled.BootFrame(64,ms,options,scene,null);
                Array.Clear(pixels);
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                    if((data[y/zoom*16+x/zoom/8]&(128>>(x/zoom%8)))!=0)
                        pixels[y*width/8+x/8]|=(byte)(128>>(x%8));
                }
                var bits=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format1bppIndexed);
                System.Runtime.InteropServices.Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);
                frame.UnlockBits(bits);
                using var buffer=new MemoryStream();
                frame.Save(buffer,ImageFormat.Gif);
                var encoded=buffer.ToArray();
                // Reuse the native GIF encoder's indexed frame and compressed data.
                int offset=13+(6<<(encoded[10]&7));
                while(encoded[offset]==0x21){
                    offset+=2;
                    while(encoded[offset]!=0)offset+=1+encoded[offset];
                    offset++;
                }
                if(encoded[offset]!=0x2c)throw new InvalidDataException("Missing image descriptor");
                file.Write(new byte[]{0x21,0xf9,4,4,5,0,0,0});
                if((encoded[offset+9]&128)==0){
                    file.Write(encoded,offset,9);
                    file.Write((byte)(0x80|(encoded[10]&7)));
                    file.Write(encoded,13,6<<(encoded[10]&7));
                    offset+=10;
                }
                file.Write(encoded,offset,encoded.Length-offset-1);
            }
            file.Write((byte)0x3b);
        }
        using var check=Image.FromFile(path);
        if(check.GetFrameCount(FrameDimension.Time)!=80)throw new InvalidDataException();
    }
}
