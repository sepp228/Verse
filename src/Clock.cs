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
    readonly CultureInfo ru=CultureInfo.GetCultureInfo("ru-RU");
    Window w;TextBlock time,date;IntPtr hwnd;double dpi;int percent=100;public int High=100;bool moving;
    DateTime stamp;
    public DeskClock(Forms.ContextMenuStrip menu){
        w=(Window)System.Windows.Markup.XamlReader.Parse(@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Title='Verse Clock' WindowStyle='None' ResizeMode='NoResize' ShowInTaskbar='False' ShowActivated='False' AllowsTransparency='True' Background='Transparent' Foreground='White' FontFamily='Segoe UI' Width='288' Height='152'>
<Viewbox Stretch='Fill'><Canvas Width='288' Height='152'>
<Canvas.Effect><DropShadowEffect BlurRadius='6' ShadowDepth='1.5' Opacity='.54'/></Canvas.Effect>
<TextBlock Name='time' Canvas.Left='6' Canvas.Top='-9' FontSize='88' FontWeight='Normal' Typography.NumeralAlignment='Tabular'/>
<TextBlock Name='date' Canvas.Left='11' Canvas.Top='102' FontSize='19' Foreground='#F6FFFFFF'/>
</Canvas></Viewbox></Window>");
        time=(TextBlock)w.FindName("time");date=(TextBlock)w.FindName("date");
        w.Left=60;w.Top=46;
        try{var a=System.IO.File.ReadAllText(file).Split(',');w.Left=int.Parse(a[0]);w.Top=int.Parse(a[1]);percent=int.Parse(a[2]);High=a.Length>3?int.Parse(a[3]):percent;}catch{}
        Resize(percent,false);
        hwnd=new WindowInteropHelper(w).EnsureHandle();
        dpi=HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice.M11;
        Mode(false);Update(DateTime.Now);
        w.MouseLeftButtonDown+=(o,e)=>{if(!moving)return;w.DragMove();Mode(false);Resize(percent,true);};
        var move=menu.Items.Add("Переместить часы",null,(o,e)=>Mode(!moving));
        var sizes=new Forms.ToolStripMenuItem("Размер часов");menu.Items.Add(sizes);
        for(int i=50;i<=200;i+=10){
            int value=i;
            var item=new Forms.ToolStripMenuItem(value+"%");
            item.Click+=(o,e)=>{High=value;Resize(value,true);};
            sizes.DropDownOpening+=(o,e)=>item.Checked=percent==value && High==value;
            sizes.DropDownItems.Add(item);
        }
        menu.Opening+=(o,e)=>{move.Text=moving?"Закрепить часы":"Переместить часы";sizes.Text="Размер часов · "+percent+" × "+High+"%";};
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
        if(save)try{System.IO.File.WriteAllText(file,(int)w.Left+","+(int)w.Top+","+percent+","+High);}catch{Forms.MessageBox.Show("Не удалось сохранить настройки часов.");}
    }
    void Update(DateTime now){
        if(now.Ticks/TimeSpan.TicksPerMinute==stamp.Ticks/TimeSpan.TicksPerMinute)return;
        stamp=now;time.Text=now.ToString("HH:mm",CultureInfo.InvariantCulture);
        date.Text=ru.TextInfo.ToTitleCase(now.ToString("dddd, d MMMM",ru));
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
