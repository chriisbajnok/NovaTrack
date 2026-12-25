using System.Drawing.Imaging;
partial class Nova {
    static void MenuTest(){
        var n=new Nova();n.timer.Stop();n.tray.Visible=false;
        n.charge=HeadsetCharge.Read();n.song=new Song("Night Ride","NOVATRACK");
        n.readings=new(49,true,false);
        n.prevButton.Enabled=n.playButton.Enabled=n.nextButton.Enabled=n.stopButton.Enabled=true;
        var menu=n.tray.ContextMenuStrip;
        menu.Opacity=0;
        menu.Show(new Point(120,120));Application.DoEvents();
        void Capture(ToolStripDropDown m,string name){
            using var image=new Bitmap(m.Width,m.Height);
            m.DrawToBitmap(image,m.ClientRectangle);
            image.Save(name+".png",ImageFormat.Png);
        }
        Capture(menu,"menu");
        var display=menu.Items.OfType<ToolStripMenuItem>().Last(i=>i.HasDropDownItems);
        display.DropDown.Opacity=0;display.ShowDropDown();Application.DoEvents();
        Capture(display.DropDown,"submenu");
        display.HideDropDown();menu.Close();
        n.Rest(true);
        if(!n.Resting||!n.Extra(n.song).GetAwaiter().GetResult()||n.previewPixels!=null)throw new Exception("Rest");
        n.restUntil=Now-1;n.skipIntro=true;n.settings=new Options{Night=false};
        if(n.Resting||n.Extra(n.song).GetAwaiter().GetResult())throw new Exception("Resume");
        n.Rest(true);n.ShowGpu();if(n.Resting)throw new Exception("GPU");
        n.tray.Dispose();menu.Dispose();
    }
}
