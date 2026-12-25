using System.Runtime.InteropServices;

// Keep Windows snap, resize, system menu and keyboard shortcuts.
sealed class StudioWindow : Form {
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);

    const int Dark=20,Border=34,Caption=35,TextColor=36;
    bool neon;
    public void Theme(bool enabled){
        if(neon==enabled)return;
        neon=enabled;
        BackColor=neon?Color.FromArgb(12,13,14):Color.FromArgb(12,16,23);
        ApplyChrome();
    }
    public bool DarkCaption{get;private set;}
    [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
    public void CaptureBar(){
        using var img=new Bitmap(Width,60);
        using var g=Graphics.FromImage(img);var h=g.GetHdc();
        try{PrintWindow(Handle,h,2);}finally{g.ReleaseHdc(h);}
        img.Save("caption.png",System.Drawing.Imaging.ImageFormat.Png);
        if(img.GetPixel(300,18).GetBrightness()>0.4f)throw new Exception("Light caption");
    }
    void ApplyChrome(){
        if(!IsHandleCreated||!OperatingSystem.IsWindowsVersionAtLeast(10,0,19041))return;
        void Set(int attr,int value)=>DwmSetWindowAttribute(Handle,attr,ref value,4);
        Set(Dark,1);int bar=neon?0x0F0E0D:0x191310;DarkCaption=DwmSetWindowAttribute(Handle,Caption,ref bar,4)==0;Set(Border,neon?0x302E2B:0x382F28);Set(TextColor,0xEBDDD5);
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);ApplyChrome();}
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg is 0x031A or 0x0320)ApplyChrome();
    }
}
