using HidSharp;
using System.Runtime.InteropServices;
using System.Drawing.Text;

partial class Options {
    public bool TrayCharge{get;set;}
    public bool LowCharge{get;set;}=true;
}

record HeadsetCharge(string State,int? Steps=null){
    public int? Percent=>Steps is int value?value*100/8:null;
    public string Label=>Percent is int p?(State=="charging"?"⚡ ":"")+"≈"+p+"%":"—";

    // Nova Pro Wireless status query, USB interface 4. Never address the spare cell.
    // Protocol reference: Sapd/HeadsetControl, steelseries_arctis_nova_pro_wireless.hpp
    public static HeadsetCharge Decode(ReadOnlySpan<byte> report){
        if(report.Length<16||report[0]!=6||report[1]!=0xb0)return null;
        if(report[15]==1)return new("offline");
        if(report[6]>8)return null;
        return report[15] switch{
            2=>new("charging",report[6]),
            8=>new("wireless",report[6]),
            _=>null
        };
    }
    public static HeadsetCharge Read(){
        bool found=false;
        try{
            foreach(int pid in new[]{0x12e0,0x12e5}){
                foreach(var dev in DeviceList.Local.GetHidDevices(0x1038,pid)){
                    if(!dev.DevicePath.Contains("&mi_04&col01",StringComparison.OrdinalIgnoreCase))continue;
                    found=true;
                    try{
                        int length=dev.GetMaxOutputReportLength();
                        if(length!=64||dev.GetMaxInputReportLength()!=64)continue;
                        using var stream=dev.Open();
                        stream.ReadTimeout=500;stream.WriteTimeout=500;
                        byte[] packet=new byte[length];packet[0]=6;packet[1]=0xb0;
                        stream.Write(packet,0,packet.Length);
                        for(int i=0;i<4;i++){
                            int n=stream.Read(packet,0,packet.Length);
                            var result=Decode(packet.AsSpan(0,n));
                            if(result!=null)return result;
                        }
                    }catch(IOException){}catch(TimeoutException){}catch(UnauthorizedAccessException){}
                }
            }
        }catch{return new("unknown");}
        return new(found?"unknown":"missing");
    }
}
partial class Nova {
    HeadsetCharge charge=new("checking");
    bool pollingCharge,warnedCharge;
    long nextCharge;
    Icon chargeIcon;
    string iconKey="";
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr handle);

    string BatterySummary=>charge.State switch{
        "offline"=>T("Füles kikapcsolva","Headset offline"),
        "missing"=>T("Nincs dokkoló","Dock offline"),
        "checking"=>T("Mérés…","Checking…"),
        "charging"=>T("Töltés ","Charging ")+charge.Label,
        "wireless"=>T("Füles ","Headset ")+charge.Label,
        _=>T("Nincs adat","No reading")
    };
    void UpdateChargeIcon(){
        var key=settings.TrayCharge&&charge.Percent.HasValue?charge.Label:"";
        if(key==iconKey)return;
        var old=chargeIcon;
        Icon replacement=null;
        if(key!=""){
            using var b=new Bitmap(32,32);
            using(var g=Graphics.FromImage(b)){
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                var color=charge.State=="charging"?Color.FromArgb(120,196,255):
                    charge.Steps<=1?Color.FromArgb(255,112,112):charge.Steps<=2?Color.FromArgb(255,190,88):Color.FromArgb(118,239,205);
                using var brush=new SolidBrush(color);
                g.FillRoundedRectangle(brush,new Rectangle(0,1,32,30),new Size(6,6));
                using var font=new Font("Arial",charge.Percent==100?18:23,FontStyle.Bold,GraphicsUnit.Pixel);
                using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
                g.DrawString(charge.Percent.ToString(),font,Brushes.Black,16,16,fmt);
            }
            var h=b.GetHicon();
            try{replacement=(Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
        }
        tray.Icon=replacement??Identity.TrayIcon;chargeIcon=replacement;iconKey=key;old?.Dispose();
    }
    void ChargeWarning(){
        if(charge.State=="charging"||charge.Steps>2){warnedCharge=false;return;}
        if(warnedCharge||charge.State!="wireless"||charge.Steps>2||!Allowed(Alert.Battery)||Resting||Now<offEnd||released||!skipIntro||Showing)return;
        warnedCharge=true;
        Notify(Alert.Battery,T("Füles · ","Headset · ")+charge.Label);
    }
    async void PollCharge(){
        if(pollingCharge||Now<nextCharge||closing)return;
        pollingCharge=true;
        try{
            var result=await Task.Run(HeadsetCharge.Read);
            if(closing)return;
            charge=result;UpdateChargeIcon();Push();
        }catch{charge=new("unknown");}
        finally{pollingCharge=false;nextCharge=Now+(charge.Percent.HasValue?30000:10000);}
    }
    static void ChargeTest(){
        var bytes=new byte[64];bytes[0]=6;bytes[1]=0xb0;
        foreach(byte state in new byte[]{1,2,8}){
            bytes[15]=state;
            for(byte step=0;step<=8;step++){
                bytes[6]=step;
                var sample=HeadsetCharge.Decode(bytes);
                int? expected=state==1?null:new[]{0,12,25,37,50,62,75,87,100}[step];
                if(sample==null||sample.Percent!=expected)throw new Exception("Invalid battery mapping");
            }
        }
        bytes[6]=9;
        if(HeadsetCharge.Decode(bytes)!=null||HeadsetCharge.Decode(bytes.AsSpan(0,10))!=null)throw new Exception("Invalid packet");
        var app=new Nova();app.timer.Stop();app.tray.Visible=false;app.skipIntro=true;
        app.settings=new Options();
        if(app.settings.TrayCharge)throw new Exception("Tray percentage should be opt-in");
        app.settings.TrayCharge=true;
        foreach(var step in new[]{8,5,2,1,0}){
            app.charge=new("wireless",step);
            app.UpdateChargeIcon();
            if(app.chargeIcon==null)throw new Exception("Tray icon");
            using var icon=app.chargeIcon.ToBitmap();icon.Save("tray-"+step+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
        app.ChargeWarning();
        if(!app.Showing||app.activeAlert!=Alert.Battery)throw new Exception("Missing low charge alert");
        app.noticeAt=-5000;app.ChargeWarning();
        if(app.Showing)throw new Exception("Repeated low charge alert");
        app.charge=new("charging",1);app.ChargeWarning();
        if(app.Showing||app.warnedCharge)throw new Exception("Charging state");
        app.charge=new("offline");app.UpdateChargeIcon();
        if(app.chargeIcon!=null)throw new Exception("Offline icon");
        app.tray.Dispose();
        var live=HeadsetCharge.Read();
        File.WriteAllText("charge-test.txt",$"27 states + invalid packets OK. Live: {live.State}, {live.Steps}/8, {live.Label}");
        if(!live.Percent.HasValue)Environment.ExitCode=2;
    }
}
