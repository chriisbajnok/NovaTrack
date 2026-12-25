using System.Drawing.Drawing2D;
partial class Nova {
    long restUntil;
    bool Resting=>Now<restUntil;
    string RestTime=>TimeSpan.FromMilliseconds(Math.Max(0,restUntil-Now)).ToString(@"mm\:ss");
    void Rest(bool enable){
        restUntil=enable?Now+900000:0;sent=0;
        if(enable){skipIntro=true;forceIntro=false;gpuUntil=demo=offEnd=trialEnd=0;noticeAt=-5000;}
    }
    void CopySong(){
        var track=song;
        if(track==null)return;
        try{
            Clipboard.SetText(track.Artist==idleScreen.Artist||track.Artist=="Playback"?track.Title:track.Artist+" — "+track.Title);
            tray.ShowBalloonTip(1400,"NovaTrack","Track copied",ToolTipIcon.Info);
        }catch{tray.ShowBalloonTip(2000,"NovaTrack","Clipboard unavailable",ToolTipIcon.Warning);}
    }
    sealed class NightMenu:ToolStripProfessionalRenderer {
        static readonly int[] NeonColors={0x39FFD0,0xBF91FF,0x4DC3FF,0xFF586D,0xFFAC50};
        public Color Bg=>owner.settings.Neon?Color.FromArgb(15,16,17):Color.FromArgb(17,23,32);
        public Color Mint=>owner.settings.Neon?Color.FromArgb(255,Color.FromArgb(NeonColors[owner.settings.Accent])):Color.FromArgb(107,239,201);
        public static readonly Color
            White=Color.FromArgb(238,244,251),Muted=Color.FromArgb(161,178,196),Line=Color.FromArgb(44,55,69);
        readonly Nova owner;
        public NightMenu(Nova app){owner=app;RoundedEdges=false;}
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)=>e.Graphics.Clear(Bg);
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
            using var pen=new Pen(Line);e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
            using var pen=new Pen(Line);e.Graphics.DrawLine(pen,14,e.Item.Height/2,e.Item.Width-14,e.Item.Height/2);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
            // The chevron is drawn next to the text.
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){}
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
            if(!e.Item.Selected||!e.Item.Enabled)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using var b=new SolidBrush(owner.settings.Neon?Color.FromArgb(28,Mint):Color.FromArgb(33,48,59));
            using var path=GraphicsPathFor(e.Item.Width,e.Item.Height);
            g.FillPath(b,path);
        }
        static GraphicsPath GraphicsPathFor(int w,int h){
            var p=new GraphicsPath();
            p.AddArc(5,1,14,14,180,90);p.AddArc(w-19,1,14,14,270,90);
            p.AddArc(w-19,h-15,14,14,0,90);p.AddArc(5,h-15,14,14,90,90);p.CloseFigure();return p;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            var item=e.Item;int w=item.Width,h=item.Height;
            var accent=item.Selected||item is ToolStripMenuItem {Checked:true};
            var c=!item.Enabled?Muted:accent?Mint:White;
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis;
            if(item.Tag is Nova n){
                using var bold=new Font("Segoe UI",11,FontStyle.Bold);
                var title=n.song?.Title??n.T("Nincs lejátszás","Nothing playing");
                var artist=n.song==null?"NovaTrack":n.song.Artist+"   ·   "+(n.paused?"Paused":n.source);
                TextRenderer.DrawText(e.Graphics,title,bold,new Rectangle(13,2,w-53,h/2),c,flags);
                TextRenderer.DrawText(e.Graphics,artist,item.Font,new Rectangle(13,h/2-2,w-39,h/2),Muted,flags);
                if(n.song!=null)Glyph(e.Graphics,"\uE8C8",w-38,h,accent?Mint:Muted);
                return;
            }
            if(item.Tag as string=="brand"){
                e.Graphics.DrawIcon(Identity.AppIcon,new Rectangle(15,(h-24)/2,24,24));
                using var bold=new Font("Segoe UI",11,FontStyle.Bold);
                TextRenderer.DrawText(e.Graphics,"NovaTrack",bold,new Rectangle(45,0,110,h),White,flags);
                TextRenderer.DrawText(e.Graphics,owner.BatterySummary,item.Font,new Rectangle(150,0,w-190,h),owner.charge.Steps<=2&&owner.charge.State=="wireless"?Color.Orange:Mint,flags|TextFormatFlags.Right);
                Glyph(e.Graphics,"\uE8A7",w-38,h,Mint);return;
            }
            if(item is ToolStripMenuItem { HasDropDownItems:true })Glyph(e.Graphics,"\uE76C",w-38,h,Muted);
            string icon=item is ToolStripMenuItem{Checked:true}?"\uE73E":item.Tag as string;
            if(icon!=null)Glyph(e.Graphics,icon,10,h,accent?Mint:Muted);
            TextRenderer.DrawText(e.Graphics,item.Text,item.Font,new Rectangle(40,0,w-64,h),c,flags);
        }
        static void Glyph(Graphics g,string icon,int x,int h,Color c){
            using var f=new Font("Segoe MDL2 Assets",11);
            TextRenderer.DrawText(g,icon,f,new Rectangle(x,0,28,h),c,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
    void QuickMenu(ContextMenuStrip menu,ToolStripMenuItem big,ToolStripMenuItem[] choices){
        var browser=browserItem;
        var renderer=new NightMenu(this);
        var font=new Font("Segoe UI",10);
        int width=318;
        void Skin(ToolStripDropDownMenu m){
            m.Font=font;m.BackColor=renderer.Bg;m.ForeColor=NightMenu.White;
            m.Renderer=renderer;m.ShowImageMargin=false;m.ShowCheckMargin=false;
            m.Padding=new Padding(3,5,3,5);
            m.MinimumSize=new Size(width+6,0);m.MaximumSize=new Size(width+6,0);
        }
        Skin(menu);
        ToolStripMenuItem Row(ToolStripDropDownMenu host,ToolStripMenuItem item,object tag=null,int height=35){
            item.AutoSize=false;item.Size=new Size(width,height);item.Tag=tag;
            host.Items.Add(item);return item;
        }
        ToolStripMenuItem Add(string text,string glyph,Action run,int height=35)=>Row(menu,new ToolStripMenuItem(text,null,(_,_)=>run()),glyph,height);
        void Rule(ToolStripDropDownMenu host)=>host.Items.Add(new ToolStripSeparator{AutoSize=false,Size=new Size(width,9)});
        var heading=Add("Open NovaTrack","brand",OpenPanel,42);
        Rule(menu);
        var playing=Row(menu,new ToolStripMenuItem("Copy track",null,(_,_)=>CopySong()),this,58);
        playing.ToolTipText="Copy artist and title";
        var strip=new FlowLayoutPanel{Size=new Size(width-8,48),WrapContents=false,Padding=new Padding(4,3,0,0),BackColor=renderer.Bg};
        var media=new[]{prevButton,playButton,nextButton,stopButton};
        var glyphs=new[]{"\uE892","\uE768","\uE893","\uE71A"};
        var buttons=new List<Button>();
        var tips=new ToolTip();
        for(int i=0;i<4;i++){
            int index=i;
            var b=new Button{FlatStyle=FlatStyle.Flat,Width=67,Height=37,Margin=new Padding(4,1,4,0),Text=glyphs[i],Font=new Font("Segoe MDL2 Assets",12),Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=i==1?Color.FromArgb(150,255,225):NightMenu.Line;
            b.Click+=(_,_)=>{menu.Close();media[index].PerformClick();};
            strip.Controls.Add(b);buttons.Add(b);
        }
        menu.Items.Add(new ToolStripControlHost(strip){AutoSize=false,Size=strip.Size,Margin=Padding.Empty,Padding=Padding.Empty});
        Rule(menu);
        var favorite=Add("Kedvenc","\uE734",Star);
        var profiles=Row(menu,new ToolStripMenuItem("Profilok"),"\uE8B7");
        var list=(ToolStripDropDownMenu)profiles.DropDown;Skin(list);
        var tools=Row(menu,new ToolStripMenuItem("Időzítők"),"\uE823");
        var times=(ToolStripDropDownMenu)tools.DropDown;Skin(times);
        foreach(int min in new[]{15,30,60,90,0}){
            var it=Row(times,new ToolStripMenuItem("",null,(_,_)=>sleepEnd=min==0?0:Now+min*60000L),"\uE708");
            times.Opening+=(_,_)=>it.Text=min==0?T("Időzítő törlése","Cancel timer"):T("Lejátszás szüneteltetése","Pause playback")+"  ·  "+min+" min";
        }
        Rule(times);
        var mute=Row(times,new ToolStripMenuItem("",null,(_,_)=>muteEnd=Now<muteEnd?0:Now+1800000),"\uE7ED");
        var blank=Row(times,new ToolStripMenuItem("",null,(_,_)=>Off()),"\uE7F4");
        var keys=Row(times,new ToolStripMenuItem("",null,(_,_)=>Page("settings")),"\uE765");
        void Profiles(){
            while(list.Items.Count>0)list.Items[0].Dispose();
            int i=0;
            foreach(string name in new[]{"NovaTrack","Focus","Vinyl","Split"}.Concat(settings.Designs.Select(d=>d.Name))){
                int index=i++;
                Row(list,new ToolStripMenuItem(name,null,(_,_)=>Profile(index)){Checked=settings.Player==index&&view==0});
            }
            Rule(list);Row(list,new ToolStripMenuItem(T("OLED-szerkesztő","OLED editor"),null,(_,_)=>Page("edit")),"\uE790");
            Row(list,new ToolStripMenuItem("Gaming",null,(_,_)=>Page("gaming")),"\uE7FC");
        }
        Profiles();
        var nightSwitch=Add("Éjszakai mód","\uE708",ToggleNight);
        var gpu=Add("GPU-hőmérséklet","\uE9CA",ShowGpu);
        var display=Row(menu,new ToolStripMenuItem("Kijelző"),"\uE7F4");
        var sub=(ToolStripDropDownMenu)display.DropDown;Skin(sub);
        foreach(var c in choices)Row(sub,c);
        Rule(sub);
        foreach(var item in new[]{clockItem,browser,artItem,big,remainingItem})Row(sub,item);
        Rule(sub);
        Row(sub,new ToolStripMenuItem("Kijelzőteszt (10 mp)",null,(_,_)=>{Test("");demo=Now+10000;}),"\uE7F4");
        var animation=Add("Indítási animáció","\uE72C",Replay);
        var rest=Add("Gyári nézet 15 percre","\uE823",()=>Rest(!Resting));
        Rule(menu);
        var exit=Add("Kilépés","\uE7E8",()=>Quit(this,EventArgs.Empty));
        void UpdateMenu(){
            strip.BackColor=renderer.Bg;
            playing.Enabled=song!=null;
            playing.AccessibleName=song==null?"Nothing playing":song.Title+" "+song.Artist+" · Copy track";
            gpu.Text=Now<gpuUntil?"Vissza a lejátszóhoz":"GPU-hőmérséklet    "+Readings.Degrees(readings.Gpu);
            rest.Text=Resting?"NovaTrack folytatása    "+RestTime:"Gyári nézet 15 percre";
            for(int i=0;i<4;i++){
                var b=buttons[i];b.Enabled=media[i].Enabled;
                b.Text=i==1&&!paused&&song!=null?"\uE769":glyphs[i];
                b.FlatAppearance.MouseOverBackColor=i==1?ControlPaint.Light(renderer.Mint):NightMenu.Line;
                b.BackColor=i==1&&b.Enabled?renderer.Mint:settings.Neon?Color.FromArgb(37,39,41):Color.FromArgb(32,42,55);
                b.ForeColor=i==1&&b.Enabled?renderer.Bg:NightMenu.White;
                string label=media[i].Text.Split("   ").Last();
                if(b.AccessibleName!=label){b.AccessibleName=label;tips.SetToolTip(b,label);}
            }
            favorite.Enabled=song!=null;favorite.Text=settings.Stars.Contains(StarName)?T("Kivétel a kedvencekből","Remove favorite"):T("Helyi kedvencekhez","Add local favorite");
            profiles.Text=T("Profil","Profile")+"    ·    "+(settings.Player<4?new[]{"NovaTrack","Focus","Vinyl","Split"}[settings.Player]:settings.Designs[settings.Player-4].Name);
            tools.Text=T("Időzítők és gyorsbillentyű","Timers and shortcut")+(sleepEnd>Now?"  "+((sleepEnd-Now+59999)/60000)+" min":"");
            mute.Text=Now<muteEnd?T("Értesítések vissza","Resume notifications"):T("Némítás 30 percre","Mute for 30 min");
            blank.Text=Now<offEnd?T("Kijelző vissza","Show display"):T("Sötét kijelző 15 percre","Blank for 15 min");
            keys.Text=T("Gyorsbillentyű","Shortcut")+"   Ctrl + Alt + "+settings.Key;
            animation.Text=T("Indítási animáció","Startup animation");exit.Text=T("Kilépés","Exit");display.Text=T("Kijelző","Display");
            string[] labels=settings.English?["Graphic player","Classic","Two lines","Idle display","Browser as YouTube Music","Cover art","Large cover","Remaining time","Test (10s)"]:["Grafikus lejátszó","Klasszikus","Két sor","Üresjárati nézet","YouTube Music ikon","Borító","Nagy borító","Hátralévő idő","Kijelzőteszt (10 mp)"];
            int j=0;foreach(var item in sub.Items.OfType<ToolStripMenuItem>())item.Text=labels[j++];
            if(settings.English){gpu.Text=Now<gpuUntil?"Back to player":"GPU    "+GPU;rest.Text=Resting?"Resume   "+RestTime:"Default display for 15 min";}
            nightSwitch.Checked=settings.Night;
            nightSwitch.Text=T("Éjszakai mód","Night mode")+"    ·    "+(settings.Night?T("Automatikus","Auto"):T("Ki","Off"));
            heading.Invalidate();playing.Invalidate();
        }
        var update=new System.Windows.Forms.Timer{Interval=500};
        update.Tick+=(_,_)=>UpdateMenu();
        menu.Opening+=(_,_)=>{Profiles();UpdateMenu();update.Start();};
        menu.Closed+=(_,_)=>update.Stop();
        menu.Disposed+=(_,_)=>{update.Dispose();tips.Dispose();font.Dispose();};
        UpdateMenu();
    }
}
