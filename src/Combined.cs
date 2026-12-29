using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using Windows.Media.Control;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;

class DesktopLyrics : NativeWindow {
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string name);
    [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dest,ref Point pt,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bmp);
    IntPtr host; Rectangle area; string last; float scale;
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr h);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    readonly string file=System.IO.Path.ChangeExtension(Application.ExecutablePath,".position");
    IntPtr icons;
    Point location,anchor;
    Size dimensions;
    bool dragging;
    public bool Editing {get;private set;}
    Timer motion=new Timer{Interval=15};
    public DesktopLyrics(){
        motion.Tick+=(o,e)=>{
            if(!dragging)return;
            Point pt=Cursor.Position;
            location=Clamp(new Point(pt.X-anchor.X,pt.Y-anchor.Y));
            var p=location;
            
            SetWindowPos(Handle,IntPtr.Zero,p.X,p.Y,0,0,0x15);
            if((Control.MouseButtons & MouseButtons.Left)==0)Lock();
        };
    }
    Point Clamp(Point p){
        return new Point(Math.Max(area.Left,Math.Min(area.Right-dimensions.Width,p.X)),
                         Math.Max(area.Top,Math.Min(area.Bottom-dimensions.Height,p.Y)));
    }
    Point Load(Point fallback){
        try{
            var coords=System.IO.File.ReadAllText(file).Split(',');
            return Clamp(new Point(int.Parse(coords[0]),int.Parse(coords[1])));
        }catch{return Clamp(fallback);}
    }
    public void MoveMode(){
        if(Editing){Lock();return;}EndDemo();
        if(!Attach())return;
        Editing=true;last=null;
        SetWindowLong(Handle,-20,0x08080080);
        SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x37);
        Paint(new List<Tuple<double,string>>{Tuple.Create(0.0,"Перетащи и отпусти")},0,1);
    }
    void Lock(){
        motion.Stop();dragging=false;Editing=false;
        ReleaseCapture();
        SetWindowLong(Handle,-20,0x080800A0);
        SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x37);
        Blank();
        try{System.IO.File.WriteAllText(file,location.X+","+location.Y);}
        catch{MessageBox.Show("Позиция закреплена до выхода. Не удалось записать её рядом с Verse.exe.");}
    }
    protected override void WndProc(ref Message m){
        if(Editing){
            if(m.Msg==0x20){Cursor.Current=Cursors.SizeAll;m.Result=new IntPtr(1);return;}
            if(m.Msg==0x201){
                var pt=Cursor.Position;
                anchor=new Point(pt.X-location.X,pt.Y-location.Y);
                dragging=true;SetCapture(Handle);motion.Start();return;
            }
            if(m.Msg==0x202 && dragging){Lock();return;}
        }
        base.WndProc(ref m);
    }

    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc,int x,int y);
    bool Free(Point pt){
        var root=GetAncestor(WindowFromPoint(pt),2);
        return root==host || root==Handle;
    }
    int desktopPoints;
    bool Uncovered(){
        desktopPoints=0;
        foreach(int x in new[]{3,dimensions.Width/2,dimensions.Width-4})
            foreach(int y in new[]{3,dimensions.Height/2,dimensions.Height-4})
                if(Free(new Point(location.X+x,location.Y+y)))desktopPoints++;
        return desktopPoints==9;
    }
    bool BehindDesktop(){
        var h=GetWindow(Handle,3);
        for(int n=0;n<500 && h!=IntPtr.Zero;n++,h=GetWindow(h,3))
            if(h==host)return true;
        return false;
    }
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int result,int size);
    public void RaiseOnDesktop(){
        if(!Enabled){if(Handle!=IntPtr.Zero && IsWindowVisible(Handle))ShowWindow(Handle,0);return;}if(Handle==IntPtr.Zero || !IsWindow(Handle) || !IsWindow(host) || last==null)return;
        if(!dragging && !Uncovered() && !(DesktopWatch.Active && desktopPoints>=6 && Exposed())){if(DesktopWatch.Refresh && !DesktopWatch.Active && IsWindowVisible(Handle))SetWindowPos(Handle,new IntPtr(-2),0,0,0,0,0x13);
            if((desktopPoints==0 || DesktopWatch.Active) && IsWindowVisible(Handle))ShowWindow(Handle,0);
            return;
        }
        int cloak;DwmGetWindowAttribute(Handle,14,out cloak,4);
        if(IsIconic(Handle))ShowWindow(Handle,4);
        if(DesktopWatch.Refresh || !IsWindowVisible(Handle) || cloak!=0 || BehindDesktop()){
            ShowWindow(Handle,8);
            DesktopWatch.Restore(Handle);
        }
    }
    public bool Preview;
    public void Demo(){
        if(Editing)return;
        Preview=true;
        last=null;
        Paint(new List<Tuple<double,string>>{Tuple.Create(0.0,"Здесь будет текст песни")},0,1);
    }
    public void EndDemo(){
        if(!Preview)return;
        Preview=false;
        Blank();
    }
    public bool Exposed(){
        return Handle!=IntPtr.Zero && Free(new Point(location.X+dimensions.Width/2,location.Y+dimensions.Height/2));
    }
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr pixels,IntPtr section,int offset);
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public int size,width,height;
        public short planes,bits;
        public int type,bytes,x,y,used,important;
    }
    byte[] pixels;
    IntPtr Surface(Bitmap bmp,IntPtr dc){
        var hdr=new Header{size=40,width=bmp.Width,height=-bmp.Height,planes=1,bits=32};
        IntPtr ptr;var image=CreateDIBSection(dc,ref hdr,0,out ptr,IntPtr.Zero,0);
        if(image==IntPtr.Zero)throw new InvalidOperationException();
        var data=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        try{
            int count=bmp.Width*bmp.Height*4;
            if(pixels==null || pixels.Length!=count)pixels=new byte[count];
            Marshal.Copy(data.Scan0,pixels,0,count);
            Marshal.Copy(pixels,0,ptr,count);
        }finally{bmp.UnlockBits(data);}
        return image;
    }

    public bool Enabled=true;
    public int Percent=100,HeightPercent=100;float layoutWidth;
    double Dpi(){using(var g=Graphics.FromHwnd(IntPtr.Zero))return g.DpiX/96.0;}
    public System.Windows.Rect Box{get{Attach();double d=Dpi();return new System.Windows.Rect(location.X/d,location.Y/d,dimensions.Width/d,dimensions.Height/d);}}
    public void SetPosition(double x,double y){
        if(!Attach())return;
        double d=Dpi();location=Clamp(new Point((int)Math.Round(x*d),(int)Math.Round(y*d)));
        SetWindowPos(Handle,IntPtr.Zero,location.X,location.Y,0,0,0x15);
        try{System.IO.File.WriteAllText(file,location.X+","+location.Y);}catch{}
    }
    public void Resize(int value,int high){
        if(value==Percent && high==HeightPercent)return;
        if(Editing)Lock();
        var box=Box;Percent=value;HeightPercent=high;area=Rectangle.Empty;
        var after=Box;SetPosition(box.X+(box.Width-after.Width)/2,box.Y+(box.Height-after.Height)/2);
        if(Preview)Demo();
    }
    bool Attach(){
        var screen=Screen.PrimaryScreen.WorkingArea;
        if(Handle!=IntPtr.Zero && IsWindow(host) && IsWindow(Handle) && area==screen)return true;
        if(Handle!=IntPtr.Zero)DestroyHandle();
        host=FindWindow("Progman",null);
        icons=FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null);
        if(icons==IntPtr.Zero){
            host=IntPtr.Zero;
            while((host=FindWindowEx(IntPtr.Zero,host,"WorkerW",null))!=IntPtr.Zero){
                icons=FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null);
                if(icons!=IntPtr.Zero)break;
            }
        }
        if(host==IntPtr.Zero || icons==IntPtr.Zero)return false;
        Flush();area=screen; last=null;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=Math.Min(g.DpiX/96f*HeightPercent/100f,area.Height/320f);
        int width=Math.Min(area.Width,(int)(620*Dpi()*Percent/100)),height=(int)(320*scale);
        layoutWidth=width/scale;dimensions=new Size(width,height);location=Load(new Point(area.Left+(area.Width-width)/2,area.Top+(area.Height-height)/2));var p=location;
        
        CreateHandle(new CreateParams{Caption="Verse Desktop",Parent=IntPtr.Zero,Style=unchecked((int)0x80000000),
            ExStyle=0x080800A0,X=p.X,Y=p.Y,Width=width,Height=height});
        SetWindowPos(Handle,new IntPtr(1),0,0,0,0,0x13);
        return true;
    }
    void Text(Graphics g,string text,float size,float center,float limit,int alpha,bool bold){
        if(String.IsNullOrWhiteSpace(text))return;
        using(var path=new GraphicsPath())
        using(var family=new FontFamily(text=="♫"?"Segoe UI Symbol":Regex.IsMatch(text,@"[ぁ-ヿ一-鿿]")?"Yu Gothic UI":"Segoe UI"))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,Trimming=StringTrimming.Word}){
            path.AddString(text,family,bold?1:0,size,new RectangleF(0,0,layoutWidth-20,5000),fmt);
            if(path.PointCount==0)return;
            var box=path.GetBounds();float ratio=Math.Min(1,limit/box.Height);
            using(var m=new Matrix(ratio,0,0,ratio,layoutWidth/2-(box.Left+box.Width/2)*ratio,center-(box.Top+box.Height/2)*ratio))path.Transform(m);
            foreach(int width in new[]{10,6,3}){
                using(var pen=new Pen(Color.FromArgb(alpha/4,0,0,0),width){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
            }
            using(var b=new SolidBrush(Color.FromArgb(alpha,255,255,255)))g.FillPath(b,path);
        }
    }
    Dictionary<string,Bitmap> cache=new Dictionary<string,Bitmap>();
    void Flush(){
        foreach(var img in cache.Values)img.Dispose();
        cache.Clear();
    }
    Bitmap Label(string text){
        Bitmap img;
        if(cache.TryGetValue(text,out img))return img;
        if(cache.Count>=12)Flush();
        img=new Bitmap(dimensions.Width,(int)(124*scale),PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(img)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(scale,scale);
            Text(g,text,text=="♫"?62:37,62,88,255,text!="♫");
        }
        cache[text]=img;return img;
    }
    public void Paint(List<Tuple<double,string>> rows,double focus,float visibility){
        if(!Enabled || !Attach())return;
        string id=rows.GetHashCode()+" "+focus.ToString("F4")+" "+visibility.ToString("F4");
        if(id==last)return;
        using(var bmp=new Bitmap(dimensions.Width,(int)(320*scale),PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(bmp)){
                if(Editing)g.Clear(Color.FromArgb(3,0,0,0));g.InterpolationMode=InterpolationMode.Bilinear;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                for(int i=Math.Max(0,(int)Math.Floor(focus)-1);i<=Math.Min(rows.Count-1,(int)Math.Ceiling(focus)+1);i++){
                    float distance=(float)(i-focus),d=Math.Abs(distance);
                    if(d>=1.58f || String.IsNullOrWhiteSpace(rows[i].Item2))continue;
                    float weight=Math.Max(0,1-d);
                    float alpha=visibility*(.76f+.24f*weight)*Math.Min(1,(1.58f-d)/.58f);
                    var img=Label(rows[i].Item2);
                    float factor=.69f+.31f*weight;
                    float width=img.Width*factor,height=img.Height*factor;
                    float x=(bmp.Width-width)/2,y=(160+84*distance)*scale-height/2;
                    using(var a=new ImageAttributes()){
                        a.SetColorMatrix(new ColorMatrix{Matrix33=alpha});
                        g.DrawImage(img,new[]{new PointF(x,y),new PointF(x+width,y),new PointF(x,y+height)},new RectangleF(0,0,img.Width,img.Height),GraphicsUnit.Pixel,a);
                    }
                }
            }
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),image=Surface(bmp,dc),old=SelectObject(dc,image);
            try{
                Point origin=new Point();int blend=0x01ff0000;
                if(UpdateLayeredWindow(Handle,IntPtr.Zero,ref location,ref dimensions,dc,ref origin,0,ref blend,2)){
                    bool initial=last==null;last=id;if(initial)RaiseOnDesktop();
                }
            }finally{SelectObject(dc,old);DeleteObject(image);DeleteDC(dc);}
        }
    }
    public bool NeedsFrame{get{return last==null || Handle==IntPtr.Zero || !IsWindow(Handle) || !IsWindow(host) || area!=Screen.PrimaryScreen.WorkingArea;}}
    public bool VisibleForAnimation{get{return Handle!=IntPtr.Zero && IsWindowVisible(Handle);}}
    public void Blank(){if(Editing || Preview)return;if(Handle!=IntPtr.Zero && last!=null){ShowWindow(Handle,0);last=null;}}
}
partial class Verse {
    DesktopLyrics view=new DesktopLyrics();
    GlobalSystemMediaTransportControlsSessionManager manager;
    string key=""; int serial; int delay;bool approximate; bool busy;
    DateTime retry=DateTime.MaxValue;
    List<Tuple<double,string>> lines=new List<Tuple<double,string>>();
    [STAThread] static void Main(){
        bool fresh;
        using(var only=new System.Threading.Mutex(true,@"Local\VerseDesktopLyrics",out fresh)){
            if(!fresh){VersePanel.Signal();return;}
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            new Verse().Run();
        }
    }
    readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
    Timer frames=new Timer{Interval=15};
    double position,sampled,rate;
    
    
    const string Note="♫";
    int misses;
    void Missing(){if(++misses==3)Hide();}
    void Hide(){
        frames.Stop(); view.Blank();
    }
    void Frame(){
        try{
            if(lines.Count==0 || !view.Enabled){Hide();return;}

            double pos=LyricTime(CurrentPosition());
            int i=lines.FindLastIndex(l=>l.Item1<=pos);
            bool instrumental=i<0 || lines[i].Item2==Note;
            double until=i+1<lines.Count?lines[i+1].Item1-pos:999;
            double transition=i+1<lines.Count && i>=0 && lines[i+1].Item2!=Note?Math.Min(.27*rate,(lines[i+1].Item1-lines[i].Item1)*.38):0;
            bool slide=until<transition && !instrumental && lines[i+1].Item2!=Note;
            double focus=i;
            if(slide){
                double t=1-until/transition;
                focus+=t*t*(3-2*t);
            }
            if(!view.Editing && !view.Preview && view.Enabled && (view.VisibleForAnimation || view.NeedsFrame)){
                if(instrumental || HoldIntro(pos))view.Paint(rest,0,1);
                else view.Paint(lines,focus,1);
            }
            int wait=400;
            if(slide && view.VisibleForAnimation)wait=20;
            else if(rate>0)wait=(int)Math.Max(18,Math.Min(400,1000*(until-(until>transition && !instrumental?transition:0))/rate));
            if(frames.Interval!=wait)frames.Interval=wait;
            frames.Start();
        }catch{Hide();}
    }
    NotifyIcon status; public void Status(string msg){if(status!=null && status.Text!="Verse · "+msg)status.Text="Verse · "+msg;}
    bool autoDemo=true;int demoTicks=0; void Run(){
        using(var menu=new ContextMenuStrip())
        using(var tray=new NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath),Text="Verse · Текст на рабочем столе",ContextMenuStrip=menu})
        using(var timer=new Timer{Interval=400}){
            menu.Items.Add("Показать пример",null,(o,e)=>{autoDemo=false;demoTicks=34;view.Demo();});
            var clock=new DeskClock(menu);var player=new Player();var mp=menu.Items.Add("Переместить плеер",null,(o,e)=>player.Move());menu.Opening+=(o,e)=>mp.Text=player.Moving?"Закрепить плеер":"Переместить плеер";var move=menu.Items.Add("Переместить текст",null,(o,e)=>view.MoveMode());menu.Opening+=(o,e)=>move.Text=view.Editing?"Закрепить здесь":"Переместить текст";menu.Items.Add(new ToolStripSeparator());
            SetupLocal(menu);LoadVoice();LoadDelay();var label=menu.Items.Add("");label.Enabled=false;menu.Opening+=(o,e)=>{var current=CurrentPosition();double diff=Math.Round(current-LyricTime(current),1);label.Text=record==""?"Нет активного текста":(offsets.ContainsKey(record)?"Эта запись · ":"Авто · ")+(diff==0?"без сдвига":Math.Abs(diff)+" с "+(diff>0?"позже":"раньше"));};
            AddSyncMenu(menu);menu.Items.Add("Текст раньше на 1 с",null,(o,e)=>Nudge(-1));
            menu.Items.Add("Текст позже на 1 с",null,(o,e)=>Nudge(1));
            menu.Items.Add("Вернуть автоподбор",null,(o,e)=>SetDelay(null));
            menu.Items.Add("Обновить текст",null,(o,e)=>{recent.Remove(CurrentId());Clear();});
            menu.Items.Add("Выйти из Verse",null,(o,e)=>Application.ExitThread());
            var panel=new VersePanel(clock,player,view,menu,tray,this);status=tray;tray.Visible=true;demoTicks=0;
            DesktopWatch.Start(player,view,clock);frames.Tick+=(o,e)=>Frame();timer.Tick+=(o,e)=>Tick();timer.Start();Application.Run();
            tray.Visible=false;
            if(view.Handle!=IntPtr.Zero)view.DestroyHandle();
        }
    }
    readonly string localFile=System.IO.Path.ChangeExtension(Application.ExecutablePath,".lyrics");
    Dictionary<string,string> local=new Dictionary<string,string>();
    string CurrentId(){return key+"|"+Math.Round(sourceDuration);}
    void SetupLocal(ContextMenuStrip menu){
        try{local=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(System.IO.File.ReadAllText(localFile))??local;}catch{}
        var info=menu.Items.Add("");info.Enabled=false;
        var add=menu.Items.Add("Выбрать текст песни…");
        var remove=menu.Items.Add("Вернуть поиск в LRCLIB");
        string selected="";
        menu.Opening+=(o,e)=>{selected=CurrentId();info.Text=status.Text;add.Enabled=key!="";remove.Visible=local.ContainsKey(selected);};
        add.Click+=(o,e)=>{
            var id=selected;
            using(var dialog=new OpenFileDialog{Filter="Текст песни (*.lrc, *.txt)|*.lrc;*.txt",Title="Выбрать текст для "+id.Split('|')[0]}){
                if(dialog.ShowDialog()!=DialogResult.OK)return;
                try{
                    var f=new System.IO.FileInfo(dialog.FileName);
                    if(f.Length>250000)throw new Exception();
                    var content=System.IO.File.ReadAllText(f.FullName,new UTF8Encoding(false,true));
                    if(string.IsNullOrWhiteSpace(content))throw new Exception();
                    local[id]=content;SaveLocal(id);
                }catch{MessageBox.Show("Выбери непустой файл LRC или TXT в UTF-8 до 250 КБ.");}
            }
        };
        remove.Click+=(o,e)=>{local.Remove(selected);SaveLocal(selected);};
    }
    void SaveLocal(string id){
        try{System.IO.File.WriteAllText(localFile,new JavaScriptSerializer().Serialize(local));}catch{MessageBox.Show("Текст доступен только до выхода из Verse.");}
        if(CurrentId()==id)Clear();
    }

    readonly string delayFile=System.IO.Path.ChangeExtension(Application.ExecutablePath,".offsets");
    Dictionary<string,int> offsets=new Dictionary<string,int>();
    string record="";
    double sourceDuration;
    int suggested;
    readonly string anchorsFile=System.IO.Path.ChangeExtension(Application.ExecutablePath,".syncpoints");
    Dictionary<string,double[]> anchors=new Dictionary<string,double[]>();
    void SavePoints(){
        try{System.IO.File.WriteAllText(anchorsFile,new JavaScriptSerializer().Serialize(anchors));}catch{MessageBox.Show("Не удалось сохранить точки синхронизации.");}
    }
    double LyricTime(double t){
        double[] p;
        if(!anchors.TryGetValue(record,out p)||p==null||p.Length!=4)return t-delay-matchShift;
        double f=p[2]>p[0]?Math.Max(0,Math.Min(1,(t-p[0])/(p[2]-p[0]))):0;
        return t-p[1]-f*(p[3]-p[1]);
    }
    void Anchor(double at,double line){
        double[] old;
        double diff=at-line;
        if(!anchors.TryGetValue(record,out old) && matchShift!=0 && !offsets.ContainsKey(record)){
            double first=lines.First(l=>l.Item2!=Note).Item1+suggested+matchShift;
            old=new[]{first,suggested+matchShift,first,suggested+matchShift};
        }
        double[] points={at,diff,at,diff};
        if(old!=null && old.Length==4){
            int j=Math.Abs(old[0]-at)>Math.Abs(old[2]-at)?0:2;
            double span=at-old[j];
            if(Math.Abs(span)>=20 && Math.Abs(diff-old[j+1])<=Math.Abs(span)*.15)
                points=span>0?new[]{old[j],old[j+1],at,diff}:new[]{at,diff,old[j],old[j+1]};
        }
        SetDelay((int)Math.Round(diff));
        anchors[record]=points;SavePoints();
    }

    void LoadDelay(){try{anchors=new JavaScriptSerializer().Deserialize<Dictionary<string,double[]>>(System.IO.File.ReadAllText(anchorsFile))??anchors;}catch{}
        try{offsets=new JavaScriptSerializer().Deserialize<Dictionary<string,int>>(System.IO.File.ReadAllText(delayFile))??new Dictionary<string,int>();}catch{}
    }
    void AddSyncMenu(ContextMenuStrip menu){
        var sync=new ToolStripMenuItem("Синхронизировать по строке");
        menu.Items.Add(sync);
        menu.Opening+=(o,e)=>{
            sync.Enabled=record!="" && lines.Any(x=>x.Item2!=Note) && frames.Enabled;
            sync.DropDownItems.Clear();
            if(!sync.Enabled)return;
            int session=serial;
            double at=CurrentPosition();
            var caption=sync.DropDownItems.Add("Какая строка началась в "+TimeSpan.FromSeconds(Math.Max(0,at)).ToString(@"m\:ss")+"?");
            caption.Enabled=false;
            int number=0;
            foreach(var line in lines.Where(v=>v.Item2!=Note)){
                var saved=line;
                string name=(++number)+". "+saved.Item2.Replace("&","&&");
                if(name.Length>56)name=name.Substring(0,55)+"…";
                var item=sync.DropDownItems.Add(name,null,(a,b)=>{
                    if(serial==session)Anchor(at,saved.Item1);
                });
                item.Enabled=Math.Abs(at-saved.Item1)<=120;
            }
        };
    }

    void SetDelay(int? value){
        if(record=="")return;
        CancelScan();matchShift=0;if(!value.HasValue){learned.Remove(record);scanned=false;}if(anchors.Remove(record))SavePoints();if(value.HasValue)offsets[record]=Math.Max(-300,Math.Min(300,value.Value));
        else offsets.Remove(record);
        delay=offsets.ContainsKey(record)?offsets[record]:suggested;
        try{System.IO.File.WriteAllText(delayFile,new JavaScriptSerializer().Serialize(offsets));}catch{MessageBox.Show("Не удалось сохранить поправку для этой записи.");}
    }
    void SelectTiming(string n,string a,double d,Song song){
        record=key+"|"+Math.Round(d);
        suggested=0;
        delay=offsets.ContainsKey(record)?offsets[record]:suggested;
    }

    void Clear(){ResetVoice();serial++;key="";record="";delay=suggested=0;sourceDuration=0;lines.Clear();Hide();retry=DateTime.MaxValue;}
static class Reader<T>{public static readonly System.Reflection.MethodInfo Method=Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetMethods().Single(x=>x.Name=="AsTask"&&x.GetGenericArguments().Length==1&&x.GetParameters()[0].ParameterType.Name.StartsWith("IAsyncOperation")&&x.GetParameters().Length==1).MakeGenericMethod(typeof(T));} public static Task<T> Read<T>(Windows.Foundation.IAsyncOperation<T> op){return (Task<T>)Reader<T>.Method.Invoke(null,new object[]{op});}
async void Tick(){
if(view.Preview && view.Exposed() && --demoTicks<=0)view.EndDemo();if(busy)return;busy=true;
try{
if(manager==null)manager=await Read(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
var s=manager.GetCurrentSession();

if(s==null){Status("Нет воспроизведения");Freeze();if(misses==3 && key!="")Clear();return;}
var info=s.GetPlaybackInfo();
if(info==null || info.PlaybackStatus!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing){Status("Пауза");Freeze();return;}
var p=await Read(s.TryGetMediaPropertiesAsync());var t=s.GetTimelineProperties();
double duration=t.EndTime.TotalSeconds,pos=t.Position.TotalSeconds;
double age=t.LastUpdatedTime.Year>2000?Math.Max(0,(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds):0;
if(String.IsNullOrWhiteSpace(p.Title)){Freeze();return;}misses=0;string id=p.Title+"|"+p.Artist;
bool changed=id!=key || (duration>0 && (sourceDuration<=0 || Math.Abs(duration-sourceDuration)>2));if(changed)errors=0;if(changed || DateTime.UtcNow>=retry){
Clear();key=id;sourceDuration=duration;Status("Поиск текста…");
string a=Regex.Replace(p.Artist??"",@"(?i)( - Topic|VEVO)$","").Trim();
string n=Regex.Replace(p.Title??"",@"(?i)\s*[\[(](?:\s*(?:official|music video|lyrics?|audio|video|аудио|видео|лирик|визуализатор|visuali[sz]er|клип|премьера|текст|официальный|4k|hd))[^\])]*[\])]","").Trim();
n=Regex.Replace(n,@"(?i)\s+(?:[-–—|]\s*)?(?:official\s+)?(?:music video|audio|аудио|lyrics|официальный клип|official video)\s*$","").Trim();n=n.Normalize(NormalizationForm.FormKC);
n=Regex.Replace(n,@"(?i)^【[^】]*(?:初音ミク|vocaloid|original|オリジナル|MV)[^】]*】\s*","");
n=Regex.Replace(n,@"(?i)\s*(?:[-–—/]|feat\.?|ft\.?)\s*(?:初音ミク|鏡音リン|鏡音レン|巡音ルカ|重音テト|Hatsune Miku|Miku Hatsune)(?:\s+for\s+.+)?$","").Trim();
n=Regex.Replace(n,@"(?i)\s*[\[(](?:V[2-6]|feat\.?\s+[^)\]]+|初音ミク|オリジナル曲|MV)[\])]\s*$","").Trim();
var parts=Regex.Split(n,@"\s+[-–—]\s+");if(parts.Length==2){a=parts[0];n=parts[1];}

Lookup(n,a,duration,serial,p.Title,p.Artist);
}
Position(pos,age,t.LastUpdatedTime.UtcTicks,info.PlaybackRate??1,changed);if(lines.Count>0){if(view.Preview && demoTicks<=35 && autoDemo)view.EndDemo();Status(probe!=null?"Ищу начало вокала":approximate?"Приблизительно · "+lookupSource:matchShift!=0?"Подстроено по вокалу":"Таймкоды · "+lookupSource);Frame();}else if(!view.Editing && !view.Preview){view.Blank();}}catch(Exception){manager=null;Freeze();}finally{busy=false;}
}
public class Song {public int id;public string artistName,trackName,syncedLyrics,plainLyrics;public double duration;}
static string Norm(string x){return Regex.Replace((x??"").ToLowerInvariant().Replace("ё","е"),@"[^\p{L}\p{N}]","");}
async void Lookup(string n,string a,double d,int version,string rawTitle,string rawArtist){
try{
if(n.Length==0||d>1800){Status("Нет подходящего трека");return;}
bool network=false;Song best=null;
string saved;string source="LRCLIB";string token=CurrentId();
if(local.TryGetValue(token,out saved)){best=new Song{plainLyrics=saved,syncedLyrics=saved,duration=d,artistName=a};source="Файл";}
else if(recent.TryGetValue(token,out best)){source="Кэш";}
else{
    try{best=await Task.Run(()=>LyricsSearch.Find(rawTitle,rawArtist,n,a,d,()=>version==System.Threading.Volatile.Read(ref serial)));}catch(WebException){network=true;}
    if(version!=serial)return;
}
if(best==null){
    try{best=await Extra(n,a,d);source="lyrics.ovh";}catch(WebException e){var res=e.Response as HttpWebResponse;if(res==null || (int)res.StatusCode!=404)network=true;}
    if(version!=serial)return;
}
if(best==null){Retry(network);return;}
errors=0;
if(source!="Файл"){
    if(recent.Count>=16)recent.Clear();
    recent[token]=best;
}
Install(best,n,a,d,source);
}catch(Exception){if(version==serial)Retry(true);}
}
}
class DesktopWatch {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetClassName(IntPtr h,StringBuilder s,int size);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    delegate void Handler(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint tid,uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a,uint b,IntPtr module,Handler callback,uint pid,uint thread,uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    static Handler callback;
    static IntPtr hook;
    static Timer timer;
    static bool last;
    static int burst;
    public static bool Active;
    public static bool Refresh;
    public static void Restore(IntPtr h){
        if(IsIconic(h))ShowWindow(h,4);
        SetWindowPos(h,new IntPtr(Active?-1:-2),0,0,0,0,0x53);
    }
    public static void Start(Player player,DesktopLyrics view,DeskClock clock){
        bool running=false;
        Action tick=()=>{
            if(running)return;
            running=true;
            try{
                var name=new StringBuilder(128);GetClassName(GetForegroundWindow(),name,128);
                Active=name.ToString()=="Progman" || name.ToString()=="WorkerW";
                if(last!=Active)burst=5;
                Refresh=burst>0;int ms=Refresh?60:180;if(timer!=null && timer.Interval!=ms)timer.Interval=ms;
                if(burst>0)burst--;
                last=Active;
                clock.SyncVisibility();player.SyncVisibility();
                view.RaiseOnDesktop();
                Refresh=false;
            }finally{running=false;}
        };
        callback=(h,e,w,o,c,t,ms)=>{burst=8;tick();};
        hook=SetWinEventHook(3,3,IntPtr.Zero,callback,0,0,2);
        timer=new Timer{Interval=125};timer.Tick+=(o,e)=>tick();timer.Start();
        Application.ApplicationExit+=(o,e)=>{timer.Stop();if(hook!=IntPtr.Zero)UnhookWinEvent(hook);};
    }
}
