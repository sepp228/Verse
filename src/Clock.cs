using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Globalization;
using Forms=System.Windows.Forms;
class DeskClock {
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point p);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int f);
    [DllImport("user32.dll")]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int val);
    readonly string file=System.IO.Path.ChangeExtension(Forms.Application.ExecutablePath,".clock");
    public static readonly string[] Codes={"ru-RU","en-US","uk-UA","tt-RU","kk-KZ","de-DE","fr-FR","es-ES","it-IT","pt-BR","tr-TR","pl-PL","ja-JP","ko-KR","zh-CN"};
    public static readonly string[] Names={"Русский","English","Українська","Татарча","Қазақша","Deutsch","Français","Español","Italiano","Português","Türkçe","Polski","日本語","한국어","简体中文"};
    public int Language {get;private set;}
    public void SetLanguage(int index){
        Language=index;
        stamp=DateTime.MinValue;
        Update(DateTime.Now);
        Resize(percent,true);
    }
    public static string FormatDate(DateTime now,int index){
        var c=CultureInfo.GetCultureInfo(Codes[index]);
        string pattern="dddd, d MMMM";
        switch(c.Name){
            case "en-US":pattern="dddd, MMMM d";break;
            case "de-DE":pattern="dddd, d. MMMM";break;
            case "fr-FR":case "it-IT":case "pl-PL":pattern="dddd d MMMM";break;
            case "es-ES":case "pt-BR":pattern="dddd, d 'de' MMMM";break;
            case "tr-TR":case "tt-RU":pattern="d MMMM dddd";break;
            case "ja-JP":case "zh-CN":pattern="M月d日 dddd";break;
            case "ko-KR":pattern="M월 d일 dddd";break;
        }
        var s=now.ToString(pattern,c);
        return c.Name=="ru-RU"?c.TextInfo.ToTitleCase(s):c.TextInfo.ToUpper(s.Substring(0,1))+s.Substring(1);
    }
    Window w;TextBlock time,date;IntPtr hwnd;double dpi;int percent=100;public int High=100;bool moving;
    DateTime stamp;
    public DeskClock(Forms.ContextMenuStrip menu){
        w=(Window)System.Windows.Markup.XamlReader.Parse(@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Title='Verse Clock' WindowStyle='None' ResizeMode='NoResize' ShowInTaskbar='False' ShowActivated='False' AllowsTransparency='True' Background='Transparent' Foreground='White' FontFamily='Segoe UI' Width='288' Height='152'>
<Viewbox Stretch='Fill'><Canvas Width='288' Height='152'>
<Canvas.Effect><DropShadowEffect BlurRadius='6' ShadowDepth='1.5' Opacity='.54'/></Canvas.Effect>
<TextBlock Name='time' Canvas.Left='6' Canvas.Top='-9' FontSize='88' FontWeight='Normal' Typography.NumeralAlignment='Tabular'/>
<Viewbox Canvas.Left='11' Canvas.Top='102' MaxWidth='266' MaxHeight='29' StretchDirection='DownOnly'><TextBlock Name='date' FontSize='19' Foreground='#F6FFFFFF'/></Viewbox>
</Canvas></Viewbox></Window>");
        time=(TextBlock)w.FindName("time");date=(TextBlock)w.FindName("date");
        w.Left=60;w.Top=46;
        try{var a=System.IO.File.ReadAllText(file).Split(',');w.Left=int.Parse(a[0]);w.Top=int.Parse(a[1]);percent=int.Parse(a[2]);High=a.Length>3?int.Parse(a[3]):percent;Language=a.Length>4?Math.Max(0,Array.IndexOf(Codes,a[4].Trim())):0;}catch{}
        Resize(percent,false);
        hwnd=new WindowInteropHelper(w).EnsureHandle();
        dpi=HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice.M11;
        Mode(false);Update(DateTime.Now);
        w.MouseLeftButtonDown+=(o,e)=>{if(!moving)return;w.DragMove();Mode(false);Resize(percent,true);};
        var move=menu.Items.Add(Ui.Move+" · "+Ui.Clock,null,(o,e)=>Mode(!moving));
        var sizes=new Forms.ToolStripMenuItem("Размер часов");menu.Items.Add(sizes);
        for(int i=50;i<=200;i+=10){
            int value=i;
            var item=new Forms.ToolStripMenuItem(value+"%");
            item.Click+=(o,e)=>{High=value;Resize(value,true);};
            sizes.DropDownOpening+=(o,e)=>item.Checked=percent==value && High==value;
            sizes.DropDownItems.Add(item);
        }
        menu.Opening+=(o,e)=>{move.Text=moving?Ui.Lock+" · "+Ui.Clock:Ui.Move+" · "+Ui.Clock;sizes.Text=Ui.Size+" · "+Ui.Clock+" · "+percent+" × "+High+"%";};
        menu.Items.Add(new Forms.ToolStripSeparator());
    }
    public int Percent{get{return percent;}}
    public bool Enabled=true;
    public void Colorize(string value){
        var brush=(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(value);
        time.Foreground=date.Foreground=brush;
    }
    public void SetPosition(double x,double y){w.Left=x;w.Top=y;Resize(percent,true);}
    public Rect Box{get{return new Rect(w.Left,w.Top,w.Width,w.Height);}}
    void Mode(bool edit){
        moving=edit;
        int style=GetWindowLong(hwnd,-20);
        SetWindowLong(hwnd,-20,edit?style&~32:style|32);
        w.Background=edit?new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(2,0,0,0)):System.Windows.Media.Brushes.Transparent;
        w.Cursor=edit?System.Windows.Input.Cursors.SizeAll:null;
    }
    public void Resize(int value,bool save){
        percent=Math.Max(50,Math.Min(200,value));var a=SystemParameters.WorkArea;
        w.Width=288*percent/100.0;w.Height=152*High/100.0;
        w.Left=Math.Max(a.Left,Math.Min(w.Left,a.Right-w.Width));
        w.Top=Math.Max(a.Top,Math.Min(w.Top,a.Bottom-w.Height));
        if(save)try{System.IO.File.WriteAllText(file,(int)w.Left+","+(int)w.Top+","+percent+","+High+","+Codes[Language]);}catch{Forms.MessageBox.Show("Не удалось сохранить настройки часов.");}
    }
    void Update(DateTime now){
        if(now.Ticks/TimeSpan.TicksPerMinute==stamp.Ticks/TimeSpan.TicksPerMinute)return;
        stamp=now;time.Text=now.ToString("HH:mm",CultureInfo.InvariantCulture);
        date.Text=FormatDate(now,Language);
    }
    public void SyncVisibility(){
        if(!Enabled){if(w.IsVisible)w.Hide();return;}Update(DateTime.Now);
        if(moving && System.Windows.Input.Mouse.LeftButton==System.Windows.Input.MouseButtonState.Pressed)return;
        foreach(double x in new[]{.08,.44,.77})foreach(double y in new[]{.22,.73}){
            var root=GetAncestor(WindowFromPoint(new System.Drawing.Point((int)((w.Left+w.Width*x)*dpi),(int)((w.Top+w.Height*y)*dpi))),2);
            if(root==hwnd)continue;
            var name=new System.Text.StringBuilder(128);GetClassName(root,name,128);
            if(name.ToString()!="Progman" && name.ToString()!="WorkerW"){if(w.IsVisible)w.Hide();return;}
        }
        bool show=!w.IsVisible || w.WindowState==WindowState.Minimized;
        if(show){w.WindowState=WindowState.Normal;w.Show();Mode(moving);}
        if(show || DesktopWatch.Refresh)DesktopWatch.Restore(hwnd);
    }
}
