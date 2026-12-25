using System.Reflection;
static class Identity {
    public static readonly Icon AppIcon=Icon.ExtractAssociatedIcon(Environment.ProcessPath)??SystemIcons.Application;
    public static readonly Icon TrayIcon=new Icon(AppIcon,16,16);
    public static Bitmap Header(){
        using var stream=typeof(Identity).Assembly.GetManifestResourceStream("NovaTrack.Header.png");
        using var image=new Bitmap(stream);
        return new Bitmap(image);
    }
    public static void Mark(Graphics g,int x,int y){
        string[] rows={
            "             #  ",
            "            ##  ",
            "           #### ",
            "  ####    ######",
            "  #####     ##  ",
            "  ######    #   ",
            "  ### ###       ",
            " ####  ### #### ",
            " ###   #######  ",
            " ###    ######  ",
            " ###     #####  ",
            "####      ###   ",
            "###       ###   "
        };
        for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
                if(rows[j][i]=='#')g.FillRectangle(Brushes.White,x+i,y+j,1,1);
    }
}
