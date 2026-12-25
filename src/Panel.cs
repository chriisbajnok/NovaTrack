using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
partial class Nova {
    void OpenLegacy(){
        if(panel!=null&&!panel.IsDisposed){panel.WindowState=FormWindowState.Normal;panel.Show();panel.Activate();return;}
        panel=new ConsoleWindow(this);
        panel.FormClosed+=(_,_)=>panel=null;
        panel.Show();
    }
    sealed class ConsoleWindow:Form {
        readonly Nova n;
        readonly Bitmap logo=Identity.Header();
        readonly System.Windows.Forms.Timer animation=new(){Interval=32};
        readonly TextBox name=new();
        readonly List<(RectangleF area,Action run,string key)> hits=new();
        readonly Dictionary<string,float> values=new();
        readonly Dictionary<(int,bool),Font> fonts=new();
        static Color C(int rgb)=>Color.FromArgb(255,Color.FromArgb(rgb));
        static readonly Color bg=C(0x0C1017),tile=C(0x151B25),line=C(0x27323F),ink=C(0xF1F6FC),dim=C(0x9CAEBF),mint=C(0x6BEFC9);
        const int W=972,H=638;
        float scale;
        int page;
        string hover="",pressed="";
        long born=Now,changed=Now,saved,trackSince=Now;
        Song seen;
        Graphics g;
        float scrollTab;

        [DllImport("user32.dll")]static extern bool ReleaseCapture();
        [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
        [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int key,ref int value,int sz);
        public ConsoleWindow(Nova owner){
            n=owner;Text="NovaTrack";Icon=Identity.AppIcon;DoubleBuffered=true;BackColor=bg;
            AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;
            scale=Math.Min(Math.Max(1f,DeviceDpi/96f),Math.Min((work.Width-24f)/W,(work.Height-24f)/H));
            ClientSize=new Size((int)(W*scale),(int)(H*scale));
            name.Text=n.settings.Name;name.MaxLength=14;name.BorderStyle=BorderStyle.None;
            name.ForeColor=ink;name.BackColor=C(0x0D131C);name.Font=new Font("Segoe UI",16*scale,FontStyle.Bold,GraphicsUnit.Pixel);
            name.Visible=false;name.AccessibleName="Startup text";Controls.Add(name);
            name.TextChanged+=(_,_)=>{n.settings.Name=string.IsNullOrWhiteSpace(name.Text)?"NovaTrack":name.Text.Trim();Save();};
            name.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){n.Replay();e.SuppressKeyPress=true;}};
            KeyPreview=true;
            KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape){Close();return;}if(e.Control&&e.KeyCode==Keys.Tab){Tab((page+1)%3);e.SuppressKeyPress=true;}if(!name.Focused&&e.KeyCode==Keys.Space&&n.playButton.Enabled)n.playButton.PerformClick();};
            animation.Tick+=(_,_)=>{if(WindowState!=FormWindowState.Minimized)Invalidate();};
            Shown+=(_,_)=>{int round=2;try{DwmSetWindowAttribute(Handle,33,ref round,4);}catch{}animation.Start();};
        }
        protected override void Dispose(bool disposing){
            if(disposing){animation.Dispose();logo.Dispose();foreach(var f in fonts.Values)f.Dispose();}
            base.Dispose(disposing);
        }
        void Save(){n.settings.Save();n.sent=0;saved=Now;}
        void Tab(int i){if(page==i)return;page=i;changed=Now;name.Visible=false;ActiveControl=null;}
        string KeyAt(MouseEventArgs e)=>hits.LastOrDefault(x=>x.area.Contains(e.X/scale,e.Y/scale)).key??"";
        protected override void OnMouseMove(MouseEventArgs e){hover=KeyAt(e);Cursor=hover==""?Cursors.Default:Cursors.Hand;}
        protected override void OnMouseLeave(EventArgs e){hover="";}
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            pressed=KeyAt(e);
            if(pressed==""&&e.Y<76*scale){ReleaseCapture();SendMessage(Handle,0xA1,2,0);}
        }
        protected override void OnMouseUp(MouseEventArgs e){
            string key=KeyAt(e);
            if(key!=""&&pressed==key)hits.LastOrDefault(h=>h.key==key).run?.Invoke();
            pressed="";
        }
        static float Ease(float a)=>1-MathF.Pow(1-Math.Clamp(a,0,1),3);
        float Tween(string key,float goal){
            float v=values.GetValueOrDefault(key,goal);v+=(goal-v)*.32f;values[key]=v;return v;
        }
        static Color Mix(Color a,Color b,float t)=>Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        static GraphicsPath Box(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();float d=Math.Min(Math.Min(w,h),r*2);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        void Rect(float x,float y,float w,float h,float r,Color color,Color? edge=null){
            using var p=Box(x,y,w,h,r);using var b=new SolidBrush(color);g.FillPath(b,p);
            if(edge.HasValue){using var pen=new Pen(edge.Value);g.DrawPath(pen,p);}
        }
        void Circle(float x,float y,float r,Color c){using var b=new SolidBrush(c);g.FillEllipse(b,x-r,y-r,r*2,r*2);}
        void Stroke(float x,float y,float x2,float y2,Color c,float width=1){
            using var p=new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawLine(p,x,y,x2,y2);
        }
        void Txt(string text,float x,float y,float w,int px,Color color,bool bold=false,int alignment=0){
            if(!fonts.TryGetValue((px,bold),out var f))fonts[(px,bold)]=f=new Font(bold?"Segoe UI Semibold":"Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel);
            using var fmt=new StringFormat{Alignment=(StringAlignment)alignment,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
            using var b=new SolidBrush(color);g.DrawString(text??"",f,b,new RectangleF(x,y-20,w,40),fmt);
        }
        float Hit(string key,float x,float y,float w,float h,Action action){
            hits.Add((new RectangleF(x,y,w,h),action,key));
            return Tween("h"+key,hover==key?1:0);
        }
        void Button(string key,string title,float x,float y,float w,Action action,bool primary=false,bool enabled=true){
            float f=enabled?Hit(key,x,y,w,42,action):0;
            float top=y-f*1.5f+(pressed==key?2:0);
            Rect(x,top,w,42,12,primary?Mix(mint,Color.White,f*.27f):Mix(C(0x242F3E),C(0x36485C),f));
            Txt(title,x,top+20,w,14,enabled?(primary?bg:ink):dim,true,1);
        }
        void Toggle(string key,string caption,string sub,float y,bool on,Action<bool> apply){
            float hot=Hit(key,528,y-30,390,60,()=>{apply(!on);Save();});
            float a=Tween("s"+key,on?1:0);
            Txt(caption,529,y-10,325,16,Mix(ink,mint,hot*.6f),true);
            Txt(sub,529,y+12,330,13,dim);
            Rect(872,y-11,42,23,12,Mix(C(0x3A4658),mint,a));
            Circle(883.5f+a*19,y+.5f,8,Mix(ink,bg,a));
        }
        void Scene(){
            var save=g.Save();
            using var frame=Box(24,86,456,324,22);g.SetClip(frame);
            using var shade=new LinearGradientBrush(new Point(22,82),new Point(484,416),C(0x133C40),C(0x171C35));
            g.FillPath(shade,frame);
            float t=(Now-born)/1000f;
            var rng=new Random(19);
            for(int i=0;i<115;i++){
                float x=(rng.Next(456)+t*(1+i%4))%456+24,y=rng.Next(324)+86;
                float r=.5f+(i%11==0?.9f:0);
                Circle(x,y,r,Color.FromArgb(94+(int)(70*Math.Sin(i+t)),mint));
            }
            var orbit=g.Save();g.TranslateTransform(250,246);g.RotateTransform(-21);
            for(int i=0;i<4;i++){
                float rx=211+34*i,ry=98+22*i;
                using var ring=new Pen(Color.FromArgb(50-i*7,mint),1);
                g.DrawEllipse(ring,-rx,-ry,2*rx,2*ry);
                float a=t*(.26f-.03f*i)+i*2;
                Circle(rx*MathF.Cos(a),ry*MathF.Sin(a),2.6f,Color.FromArgb(160,mint));
            }
            g.Restore(orbit);
            Txt("OLED  /  LIVE PREVIEW",44,112,250,12,mint,true);
            Txt(n.bound?n.screenName:"GG…",285,112,171,13,ink,true,2);
            float lift=12*(1-Ease((Now-born)/600f));
            g.TranslateTransform(0,lift);
            for(int i=10;i>0;i--)Rect(53-i,149-i,398+i*2,192+i*2,29+i,Color.FromArgb(10,Color.Black));
            Rect(53,145,398,193,29,C(0x0A0D12),C(0x586371));
            Rect(56,148,392,187,26,C(0x161D24),C(0x262F38));
            Rect(69,162,280,158,17,C(0x020406),C(0x303A44));
            if(n.previewPixels!=null){
                g.SmoothingMode=SmoothingMode.None;
                for(int i=0;i<n.previewPixels.Length;i++){
                    int b=n.previewPixels[i];if(b==0)continue;
                    for(int j=0;j<8;j++)if((b&(128>>j))!=0)g.FillRectangle(Brushes.White,81+(i%16*8+j)*2,177+i/16*2,2,2);
                }
                g.SmoothingMode=SmoothingMode.AntiAlias;
            }else{
                Txt(n.bound?n.screenName:"SteelSeries GG",78,231,262,17,ink,true,1);
                Txt(n.bound?n.timeText:"Connecting…",78,255,262,13,dim,false,1);
            }
            Circle(398,242,40,C(0x070B10));
            using var knob=new LinearGradientBrush(new Point(365,195),new Point(428,277),C(0x596572),C(0x12171E));
            g.FillEllipse(knob,362,206,72,72);
            for(int i=0;i<60;i++){
                float a=i*MathF.PI/30;
                Stroke(398+35*MathF.Cos(a),242+35*MathF.Sin(a),398+32*MathF.Cos(a),242+32*MathF.Sin(a),C(0x101822));
            }
            Circle(398,242,31,C(0x121820));g.FillEllipse(knob,370,214,56,56);
            Circle(398,242,26,C(0x242D37));Circle(398,221,2,mint);
            Txt("ARCTIS NOVA PRO WIRELESS",38,374,428,12,C(0xBDD2DF),true,1);
            g.Restore(save);
        }
        void Transport(){
            Rect(24,425,456,189,22,tile,line);
            if(seen!=n.song){seen=n.song;trackSince=Now;}
            float shift=14*(1-Ease((Now-trackSince)/320f));
            Txt(n.song?.Title??"Waiting for playback",45+shift,458,407,21,ink,true);
            Txt(n.song?.Artist??"Play a track in your media player.",45+shift,485,409,14,dim);
            double total=n.song==null?0:n.duration;
            double pos=Math.Clamp(n.position+(Now-n.anchor)*n.speed/1000d,0,total);
            float ratio=total>0?(float)(pos/total):0;
            Rect(48,511,406,4,2,C(0x303C49));
            if(ratio>0){Rect(48,511,Math.Max(4,406*ratio),4,2,mint);Circle(48+406*ratio,513,4,mint);}
            Txt(Clock(pos),45,564,80,14,dim,true);
            Txt(total>0?Clock(total):"--:--",376,564,80,14,dim,true,2);
            foreach(int i in new[]{-1,0,1}){
                float x=252+62*i,y=564;
                var b=i==0?n.playButton:i<0?n.prevButton:n.nextButton;
                string k="media"+i;
                float hot=b.Enabled?Hit(k,x-24,y-24,48,48,b.PerformClick):0;
                float r=(i==0?24:19)+hot*2-(pressed==k?2:0);
                if(i==0||hot>0)Circle(x,y,r,i==0?(b.Enabled?mint:C(0x33404E)):C(0x283644));
                var c=b.Enabled?(i==0?bg:ink):C(0x788696);
                if(i==0&&!n.paused&&n.song!=null){
                    Rect(x-7,y-9,5,18,2,c);Rect(x+2,y-9,5,18,2,c);
                }else{
                    int dir=i==0?1:i;
                    using var brush=new SolidBrush(c);
                    g.FillPolygon(brush,new PointF[]{new(x-dir*6,y-8),new(x+dir*(i==0?9:5),y),new(x-dir*6,y+8)});
                    if(i!=0)Stroke(x+dir*7,y-7,x+dir*7,y+7,c,2.4f);
                }
            }
        }
        void Settings(){
            Rect(496,86,452,528,22,tile,line);
            Rect(520,110,404,46,15,C(0x0C1119));
            scrollTab+=(page-scrollTab)*.3f;
            Rect(524+scrollTab*132,114,132,38,12,C(0x293543));
            string[] tabs={"Display","Animation","System"};
            for(int i=0;i<3;i++){
                int id=i;
                float h=Hit("tab"+id,524+i*132,114,132,38,()=>Tab(id));
                Txt(tabs[i],524+i*132,132,132,15,page==i?mint:Mix(dim,ink,h),true,1);
            }
            float offset=12*(1-Ease((Now-changed)/240f));
            var state=g.Save();g.TranslateTransform(0,offset);
            if(page==0){
                Txt("OLED display",527,198,376,24,ink,true);
                Toggle("clock","Idle clock","Show the date and time when idle",255,n.clockOn,x=>{n.clockItem.Checked=x;if(!x)n.settings.Rotate=false;});
                Toggle("rotate","Rotate screens","Cycle through idle screens",322,n.settings.Rotate&&n.clockOn,x=>{n.settings.Rotate=x;if(x)n.clockItem.Checked=true;});
                Toggle("shift","OLED pixel shift","Move the image slightly every minute",389,n.settings.Shift,x=>n.settings.Shift=x);
                Toggle("left","Remaining time","Count down to the end of the track",456,n.remaining,x=>n.remainingItem.Checked=x);
                Toggle("art","Cover art","Replace the source icon with artwork",523,n.showCover,x=>n.artItem.Checked=x);
            }else if(page==1){
                Txt("Startup animation",527,198,376,24,ink,true);
                Toggle("boot","Play on startup","When NovaTrack launches",252,n.settings.Intro,x=>n.settings.Intro=x);
                Txt("DISPLAY NAME",528,304,280,12,dim,true);
                Rect(530,323,384,44,11,C(0x0D131C),name.Focused?mint:line);
                Txt(name.Text.Length+" / 14",838,345,64,12,dim,false,2);
                Txt("ANIMATION",528,397,310,12,dim,true);
                string[] titles={"Orbit","Warp","Rain"};
                for(int i=0;i<3;i++){
                    int id=i;float x=530+130*i;
                    float a=Hit("scene"+i,x,417,124,80,()=>{n.settings.Scene=id;Save();});
                    bool selected=n.settings.Scene==i;
                    Rect(x,417,124,80,13,selected?C(0x17342F):Mix(C(0x202A36),C(0x2F4251),a),selected?mint:line);
                    var color=selected?mint:dim;
                    using var pen=new Pen(color,1.6f);
                    float cx=x+62,cy=445,t=Now%60000/1000f;
                    if(i==0){
                        g.DrawEllipse(pen,cx-11,cy-11,22,22);
                        g.DrawEllipse(pen,cx-21,cy-5,42,10);
                        Circle(cx+21*MathF.Cos(t*2),cy+5*MathF.Sin(t*2),2.6f,color);
                    }else if(i==1){
                        for(int j=0;j<10;j++){float ang=j*.628f,r=4+(j*4+t*8)%9;Stroke(cx+r*MathF.Cos(ang),cy+r*MathF.Sin(ang),cx+(r+4)*MathF.Cos(ang),cy+(r+4)*MathF.Sin(ang),color,1.7f);}
                    }else for(int j=-2;j<=2;j++){
                        float y=cy-13+(t*22+(j+2)*15)%22;
                        Stroke(cx+j*7,y,cx+j*7-2,y+7,color,2);
                    }
                    Txt(titles[i],x,477,124,14,color,true,1);
                }
                Button("replay","Play on dock",530,520,384,n.Replay,true);
            }else{
                Txt("Devices",527,198,376,24,ink,true);
                Txt("NVIDIA GPU",528,243,210,13,dim,true);
                Txt(Readings.Degrees(n.readings.Gpu),528,279,140,30,ink,true);
                Button("gpu",Now<n.gpuUntil?"Back":"Show GPU on dock",709,249,205,n.ShowGpu,true);
                Txt(n.shortcut?.Active==true?"Ctrl + Alt + G   ·   15 seconds":"Manual view   ·   15 seconds",528,315,375,13,dim);
                Toggle("rest","Default display for 15 min",n.Resting?"Time until return: "+n.RestTime:"Keep the music playing",367,n.Resting,n.Rest);
                Stroke(530,409,913,409,line);
                Toggle("dc","Discord priority","Give GG control during calls",452,n.settings.Discord,x=>{n.settings.Discord=x;n.nextSensor=0;});
                Txt(n.readings.Bridge?"GG Discord integration is running.":"GG → Engine → Apps → Discord",528,500,390,13,dim);
                Button("handoff",n.released?"Back to NovaTrack":"Switch to Discord",530,519,384,()=>{
                    n.Rest(false);n.suppressDiscord=n.released;n.discordManual=!n.released;n.gpuUntil=0;n.skipIntro=true;n.sent=0;n.demo=0;
                },false,n.readings.Bridge||n.released);
            }
            g.Restore(state);
            if(page==1){
                name.SetBounds((int)(543*scale),(int)((334+offset)*scale),(int)(278*scale),(int)(24*scale));
                if(!name.Visible)name.Visible=true;
            }
            if(Now-saved<1700)Txt("Saved",523,587,396,13,mint,true,1);
            else Txt(page==0?"Right-click the tray icon for more display modes.":page==1?"The preview lasts 7.6 seconds.":"Changes are saved automatically.",514,586,416,13,dim,false,1);
        }
        protected override void OnPaint(PaintEventArgs e){
            g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
            hits.Clear();g.Clear(bg);g.DrawImage(logo,26,19,216,47);
            Txt("ARCTIS NOVA PRO WIRELESS",84,58,224,10,dim,true);
            float pulse=.5f+.5f*MathF.Sin((Now%5000)/5000f*4*MathF.PI);
            var active=n.bound?mint:C(0xFFC680);
            Circle(674,41,7+pulse*3,Color.FromArgb(25,active));Circle(674,41,4,active);
            Txt(n.bound?"GG connected":"Waiting for GG",689,40,162,14,active,true);
            float min=Hit("min",857,18,40,42,()=>WindowState=FormWindowState.Minimized);
            float close=Hit("close",907,18,40,42,Close);
            Rect(857,18,40,42,12,Mix(bg,tile,min));Rect(907,18,40,42,12,Mix(bg,C(0x862F4A),close));
            Stroke(870,41,884,41,ink,1.6f);Stroke(921,34,933,46,ink,1.6f);Stroke(921,46,933,34,ink,1.6f);
            Scene();Transport();Settings();
        }
        public void CheckNavigation(){
            if(Environment.GetCommandLineArgs().Contains("--verify-local-options")){
                Tab(1);Invalidate();Update();
                int original=n.settings.Scene;
                foreach(int i in new[]{1,2,original}){
                    hits.Single(x=>x.key=="scene"+i).run();
                    if(Options.Load().Scene!=i)throw new Exception("Save");
                }
            }
            foreach(var key in new[]{"tab1","tab2","tab0"}){
                Invalidate();Update();
                var hit=hits.Single(x=>x.key==key);
                var e=new MouseEventArgs(MouseButtons.Left,1,(int)((hit.area.X+4)*scale),(int)((hit.area.Y+4)*scale),0);
                OnMouseDown(e);OnMouseUp(e);
                if(key!="tab"+page)throw new Exception("Navigation");
            }
        }
        public void Snapshot(int i){
            page=i;scrollTab=i;born=changed=trackSince=Now-2000;
            name.Visible=i==1;Invalidate();Update();
            using var img=new Bitmap(Width,Height);
            DrawToBitmap(img,ClientRectangle);img.Save($"panel-{i}.png",ImageFormat.Png);
        }
    }



    static void DashboardTest(){
        var n=new Nova();n.timer.Stop();n.tray.Visible=false;
        n.readings=MonitorData.Read(true);
        foreach(int h in Oled.Heights)foreach(int t in new[]{-1,250,1500,3000,4250,5700,7050}){
            var image=Oled.Special(h,t,n.settings.Name,n.readings.Gpu,true);
            File.Move($"preview-{h}.png",$"special-{h}-{t}.png",true);
            if(Oled.Shift(image,1,-1).All(b=>b==0))throw new Exception("Image");
        }
        n.previewPixels=Oled.Special(64,5100,n.settings.Name,n.readings.Gpu);
        n.shortcut=new Shortcut(n.ShowGpu);
        n.OpenLegacy();
        var window=(ConsoleWindow)n.panel;
        window.CheckNavigation();
        for(int i=0;i<3;i++)window.Snapshot(i);
        foreach(var scene in new[]{1,2})foreach(int h in Oled.Heights)for(int t=0;t<7600;t+=48){
            var frame=Oled.Special(h,t,"NovaTrack",null,false,scene);
            if(frame.Length!=16*h)throw new Exception("Frame");
        }
        using var img=new Bitmap(n.panel.Width,n.panel.Height);
        n.panel.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
        img.Save("panel.png",ImageFormat.Png);
        n.panel.Dispose();File.WriteAllText("dashboard.txt",n.readings.ToString()+" shortcut="+n.shortcut.Active);n.shortcut.Dispose();
    }
}
