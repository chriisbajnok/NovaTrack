using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
partial class Nova {
    void OpenPanel(){
        if(panel!=null&&!panel.IsDisposed){panel.WindowState=FormWindowState.Normal;panel.Show();panel.Activate();return;}
        var bg=Color.FromArgb(16,19,25);
        var tile=Color.FromArgb(27,32,41);
        var muted=Color.FromArgb(167,180,197);
        var mint=Color.FromArgb(107,239,201);
        var form=panel=new Form{Text="NovaTrack  /  DockAPP",BackColor=bg,ForeColor=Color.White,Font=new Font("Segoe UI",10),ClientSize=new Size(714,542),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle,StartPosition=FormStartPosition.CenterScreen,AutoScaleMode=AutoScaleMode.None};
        Label LabelAt(string text,int x,int y,int width,int height,float size,Color color,bool bold=false){
            var a=new Label{Text=text,Bounds=new Rectangle(x,y,width,height),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            form.Controls.Add(a);return a;
        }
        Button ButtonAt(string text,int x,int y,int width,Action run,bool primary=false){
            var b=new Button{Text=text,Bounds=new Rectangle(x,y,width,36),Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel),BackColor=primary?mint:tile,ForeColor=primary?bg:Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>run();form.Controls.Add(b);return b;
        }
        void Toggle(string text,int x,int y,bool initial,Action<bool> apply){
            var c=new CheckBox{Checked=initial,Text="  "+text,Bounds=new Rectangle(x,y,325,30),Font=new Font("Segoe UI",14,GraphicsUnit.Pixel),Cursor=Cursors.Hand,FlatStyle=FlatStyle.Standard};
            c.CheckedChanged+=(_,_)=>{apply(c.Checked);settings.Save();sent=0;};form.Controls.Add(c);
        }
        LabelAt("NovaTrack",24,12,250,42,29,Color.White,true);
        LabelAt("ARCTIS NOVA PRO WIRELESS",26,55,300,18,11,muted,true);
        var state=LabelAt("",355,19,330,32,14,mint,true);state.TextAlign=ContentAlignment.MiddleRight;
        var preview=new PictureBox{Bounds=new Rectangle(25,92,384,192),BackColor=Color.Black};
        form.Controls.Add(preview);
        preview.Paint+=(_,e)=>{
            if(previewPixels==null){
                TextRenderer.DrawText(e.Graphics,screenName,form.Font,preview.ClientRectangle,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                return;
            }
            for(int y=0;y<64;y++)for(int x=0;x<128;x++)
                if((previewPixels[y*16+x/8]&(128>>(x%8)))!=0)e.Graphics.FillRectangle(Brushes.White,x*3,y*3,3,3);
        };
        LabelAt("NVIDIA GPU",434,89,255,19,12,muted,true);
        var gpu=LabelAt("—",431,107,250,48,34,Color.White,true);
        var gpuButton=ButtonAt("Show GPU on dock",434,162,254,ShowGpu,true);
        LabelAt(shortcut?.Active==true?"Ctrl + Alt + G   ·   15 seconds":"Manual view   ·   15 seconds",434,200,260,25,13,muted);
        var dc=ButtonAt("Switch to Discord",434,241,254,()=>{
            suppressDiscord=released;discordManual=!released;gpuUntil=0;skipIntro=true;sent=0;demo=0;
        });
        var current=LabelAt("",25,290,662,28,14,muted);
        LabelAt("DISPLAY",25,335,290,20,12,mint,true);
        LabelAt("STARTUP AND CONTROLS",362,335,316,20,12,mint,true);
        Toggle("Alternate clock and GPU temperature",25,359,settings.Rotate,x=>settings.Rotate=x);
        Toggle("OLED pixel shift",25,392,settings.Shift,x=>settings.Shift=x);
        Toggle("Give Discord priority during calls",25,425,settings.Discord,x=>{settings.Discord=x;nextSensor=0;});
        var bridge=LabelAt("",25,461,330,51,13,muted);
        Toggle("Startup animation",362,359,settings.Intro,x=>settings.Intro=x);
        var input=new TextBox{Text=settings.Name,Bounds=new Rectangle(365,398,180,29),MaxLength=14,BackColor=tile,ForeColor=Color.White,Font=new Font("Segoe UI",16,GraphicsUnit.Pixel),BorderStyle=BorderStyle.FixedSingle};
        form.Controls.Add(input);
        input.TextChanged+=(_,_)=>{settings.Name=string.IsNullOrWhiteSpace(input.Text)?"NovaTrack":input.Text.Trim();settings.Save();};
        ButtonAt("Replay",557,392,131,Replay);
        Toggle("Show GPU with dial (experimental)",362,437,settings.Wheel,x=>dial.Enabled=settings.Wheel=x);
        LabelAt("In volume mode, turn down one notch,\nthen back up. Repeat once quickly.",365,471,322,48,13,muted);
        var refresh=new System.Windows.Forms.Timer{Interval=120};
        void Update(){
            preview.Invalidate();
            state.Text=bound?"●  "+screenName:"○  Waiting for GG";
            current.Text=song==null?"No active track":song.Title+"   /   "+song.Artist;
            gpu.Text=Readings.Degrees(readings.Gpu);
            dc.Enabled=readings.Bridge||released;
            dc.Text=released?"Back to NovaTrack":"Switch to Discord";
            gpuButton.Text=Now<gpuUntil?"Back to player":"Show GPU on dock";
            bridge.Text=readings.Bridge?(readings.Call&&released?"Discord mic active · GG has priority":"GG Discord integration is running.\nGG can display speaker names."):"Discord integration is off.\nGG → Engine → Apps → Discord";
        }
        refresh.Tick+=(_,_)=>Update();
        form.FormClosed+=(_,_)=>{refresh.Dispose();panel=null;};
        Update();refresh.Start();form.Show();
    }
    static void DashboardTest(){
        var n=new Nova();n.timer.Stop();n.tray.Visible=false;
        n.readings=MonitorData.Read(true);
        var g=new Dial.Gesture();
        if(g.Feed(21,100)||g.Feed(20,200)||g.Feed(21,300)||!g.Feed(20,400))throw new Exception("Dial");
        foreach(int h in Oled.Heights)foreach(int t in new[]{-1,250,1500,3000,4250,5700,7050}){
            var image=Oled.Special(h,t,n.settings.Name,n.readings.Gpu,true);
            File.Move($"preview-{h}.png",$"special-{h}-{t}.png",true);
            if(Oled.Shift(image,1,-1).All(b=>b==0))throw new Exception("Image");
        }
        n.previewPixels=Oled.Special(64,5100,n.settings.Name,n.readings.Gpu);
        n.shortcut=new Shortcut(n.ShowGpu);
        n.OpenPanel();
        using var img=new Bitmap(n.panel.Width,n.panel.Height);
        n.panel.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
        img.Save("panel.png",ImageFormat.Png);
        n.panel.Dispose();File.WriteAllText("dashboard.txt",n.readings.ToString()+" shortcut="+n.shortcut.Active);n.shortcut.Dispose();
    }
}
