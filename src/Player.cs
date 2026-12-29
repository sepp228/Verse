using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;
using System.Text.RegularExpressions;
class Player {
[DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point p);
[DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int f);
[DllImport("user32.dll")]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
Window w; IntPtr hwnd; bool moving,busy,playing;
GlobalSystemMediaTransportControlsSessionManager manager;
string key="",file=System.IO.Path.ChangeExtension(System.Windows.Forms.Application.ExecutablePath,".player");
double length,scale;
T E<T>(string name){return (T)w.FindName(name);}
public Player(){
w=(Window)System.Windows.Markup.XamlReader.Parse(@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='440' Height='206' ShowActivated='False' ShowInTaskbar='False' WindowStyle='None' ResizeMode='NoResize' AllowsTransparency='True' Background='Transparent' Foreground='White' Title='Verse Player'>
<Window.Resources><Style TargetType='TextBlock'><Setter Property='Effect'><Setter.Value><DropShadowEffect BlurRadius='5' ShadowDepth='1' Opacity='.76'/></Setter.Value></Setter></Style><Style TargetType='Button'><Setter Property='Effect'><Setter.Value><DropShadowEffect BlurRadius='6' ShadowDepth='1' Opacity='.58'/></Setter.Value></Setter><Setter Property='Cursor' Value='Hand'/><Setter Property='FontFamily' Value='Segoe MDL2 Assets'/><Setter Property='Foreground' Value='White'/><Setter Property='FontSize' Value='23'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Name='b' Background='Transparent' CornerRadius='14'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#30FFFFFF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='.6'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style></Window.Resources>
<Border Name='glass' CornerRadius='30' BorderThickness='1' ClipToBounds='True'>
<Border.BorderBrush><LinearGradientBrush StartPoint='.08,0' EndPoint='.91,1'><GradientStop Color='#F3FFFFFF'/><GradientStop Offset='.26' Color='#50E7FAFF'/><GradientStop Offset='.52' Color='#25FFFFFF'/><GradientStop Offset='.83' Color='#80C9E1FF'/><GradientStop Offset='1' Color='#D5FFFFFF'/></LinearGradientBrush></Border.BorderBrush>
<Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='.4,1'><GradientStop Color='#5874849D'/><GradientStop Offset='.45' Color='#63142136'/><GradientStop Offset='1' Color='#87202A40'/></LinearGradientBrush></Border.Background>
<Grid><Viewbox Stretch='Fill'><Canvas Width='438' Height='204'>
<Rectangle Name='blur' Width='438' Height='204' RadiusX='29' RadiusY='29' Opacity='.17'/>
<Rectangle Width='438' Height='204' RadiusX='29' RadiusY='29' IsHitTestVisible='False'>
<Rectangle.Fill><RadialGradientBrush Center='.18,0' GradientOrigin='.18,0' RadiusX='.8' RadiusY='.64'><GradientStop Color='#54FFFFFF'/><GradientStop Offset='.6' Color='#13EEFAFF'/><GradientStop Offset='1' Color='#00FFFFFF'/></RadialGradientBrush></Rectangle.Fill>
</Rectangle>
<Rectangle Width='436' Height='202' Canvas.Left='1' Canvas.Top='1' RadiusX='28' RadiusY='28' StrokeThickness='2' IsHitTestVisible='False'>
<Rectangle.Stroke><LinearGradientBrush StartPoint='0,0' EndPoint='.16,1'><GradientStop Color='#53FFFFFF'/><GradientStop Offset='.2' Color='#07FFFFFF'/><GradientStop Offset='.82' Color='#02FFFFFF'/><GradientStop Offset='1' Color='#29C9ECFF'/></LinearGradientBrush></Rectangle.Stroke>
</Rectangle>
<Path Data='M 6 27 Q 8 5 32 4 L 366 4 Q 194 9 124 40 Q 39 82 6 66 Z' IsHitTestVisible='False'><Path.Fill><LinearGradientBrush StartPoint='0,0' EndPoint='0,1'><GradientStop Color='#22FFFFFF'/><GradientStop Offset='1' Color='#00FFFFFF'/></LinearGradientBrush></Path.Fill></Path></Canvas></Viewbox><Viewbox Name='vinyl' HorizontalAlignment='Left'><Canvas Width='206' Height='204'><Grid Canvas.Left='23' Canvas.Top='23' Width='158' Height='158' RenderTransformOrigin='.5,.5' Name='disc'>
<Grid.RenderTransform><RotateTransform/></Grid.RenderTransform>
<Ellipse><Ellipse.Effect><DropShadowEffect BlurRadius='15' Opacity='.65'/></Ellipse.Effect><Ellipse.Fill><LinearGradientBrush EndPoint='.7,1'><GradientStop Color='#050509'/><GradientStop Offset='.32' Color='#292933'/><GradientStop Offset='.46' Color='#09080B'/><GradientStop Offset='.73' Color='#09090C'/><GradientStop Offset='.83' Color='#23232A'/><GradientStop Offset='1' Color='Black'/></LinearGradientBrush></Ellipse.Fill></Ellipse>
<Ellipse Width='108' Height='108' Name='cover' Fill='#875578' Stroke='#40FFFFFF' StrokeThickness='2'/>
<TextBlock Name='note' Text='♫' FontSize='40' VerticalAlignment='Center' HorizontalAlignment='Center'/>
</Grid>
<Canvas Canvas.Left='164' Canvas.Top='25'><Canvas.Effect><DropShadowEffect BlurRadius='6'/></Canvas.Effect><Ellipse Width='32' Height='32' Fill='#332C40'/><Path Data='M22,-5 L5,74 Q2,92 -12,108' Stroke='#D7D6E0' StrokeThickness='4'/><Ellipse Canvas.Left='9' Canvas.Top='9' Width='14' Height='14' Fill='#ECEBEE'/><Path Data='M-9,102 L-20,118' Stroke='#514C59' StrokeThickness='12'/></Canvas></Canvas></Viewbox><Canvas Name='controls'>
<TextBlock Name='title' Canvas.Left='222' Canvas.Top='22' Width='200' FontFamily='Georgia' FontWeight='Bold' FontSize='21' TextTrimming='CharacterEllipsis' Text='YouTube'/>
<TextBlock Name='artist' Canvas.Left='222' Canvas.Top='51' Width='197' FontFamily='Georgia' FontSize='16' Foreground='#EFFFFFFF' TextTrimming='CharacterEllipsis' Text='Включи музыку'/>
<Grid Name='bar' Canvas.Left='222' Canvas.Top='83' Width='193' Height='20' Background='Transparent' Cursor='Hand'><Border Background='#56FFFFFF' Height='5' CornerRadius='3'/><Border Name='fill' HorizontalAlignment='Left' Width='0' Background='White' Height='5' CornerRadius='3'/></Grid>
<TextBlock Name='elapsed' Canvas.Left='222' Canvas.Top='103' FontSize='15' Text='0:00'/><TextBlock Name='total' Canvas.Right='23' Canvas.Top='103' FontSize='15' Text='0:00'/>
<Button Canvas.Left='222' Canvas.Top='129' Name='prev' Content='&#xE892;' Width='54' Height='48' ToolTip='Предыдущая'/>
<Button Canvas.Left='289' Canvas.Top='129' Name='play' Content='&#xE768;' Width='60' Height='48' FontSize='30' ToolTip='Пуск / пауза'/>
<Button Canvas.Left='361' Canvas.Top='129' Name='next' Content='&#xE893;' Width='54' Height='48' ToolTip='Следующая'/>
</Canvas></Grid></Border></Window>");
hwnd=new WindowInteropHelper(w).EnsureHandle();scale=HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice.M11;
var area=SystemParameters.WorkArea;w.Left=(area.Width-w.Width)/2;w.Top=Math.Max(12,area.Bottom-625);
try{var a=System.IO.File.ReadAllText(file).Split(',');w.Left=Math.Max(0,Math.Min(area.Right,int.Parse(a[0])));w.Top=Math.Max(0,Math.Min(area.Bottom,int.Parse(a[1])));}catch{}
var disc=E<Grid>("disc");
for(int i=112;i<158;i+=4)disc.Children.Add(new System.Windows.Shapes.Ellipse{Width=i,Height=i,Stroke=new SolidColorBrush(Color.FromArgb(18,255,255,255)),StrokeThickness=.7});
E<Button>("prev").Click+=(o,e)=>Command(-1);
E<Button>("next").Click+=(o,e)=>Command(1);
E<Button>("play").Click+=(o,e)=>Command(0);
var bar=E<Grid>("bar");bar.MouseLeftButtonDown+=(o,e)=>Command(2,e.GetPosition(bar).X/bar.ActualWidth);
w.PreviewMouseLeftButtonDown+=(o,e)=>{if(!moving)return;e.Handled=true;w.DragMove();moving=false;w.Cursor=null;try{System.IO.File.WriteAllText(file,(int)w.Left+","+(int)w.Top);}catch{}};
var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};int ticks=0;
timer.Tick+=(o,e)=>{if(++ticks%5==1)Update();};timer.Start();
}
public void Move(){moving=!moving;w.Cursor=moving?System.Windows.Input.Cursors.SizeAll:null;}
public bool Moving{get{return moving;}}
public bool Enabled=true;
public Rect Box{get{return new Rect(w.Left,w.Top,w.Width,w.Height);}}
public void SetPosition(double x,double y){
    var a=SystemParameters.WorkArea;w.Left=Math.Max(a.Left,Math.Min(a.Right-w.Width,x));w.Top=Math.Max(a.Top,Math.Min(a.Bottom-w.Height,y));
    try{System.IO.File.WriteAllText(file,(int)w.Left+","+(int)w.Top);}catch{}
}
public void Resize(int percent,int high){
    w.Width=440*percent/100.0;w.Height=206*high/100.0;
    double x=w.Width-2,y=w.Height-2;
    bool vertical=x/y<1.26;
    double d=vertical?Math.Min(x,y*.49):Math.Min(y,x*.48);
    var v=E<Viewbox>("vinyl");v.Width=d;v.Height=d;v.VerticalAlignment=VerticalAlignment.Top;
    v.Margin=new Thickness(vertical?(x-d)/2:0,vertical?0:(y-d)/2,0,0);
    var ctrl=E<Canvas>("controls");
    double available=vertical?x:x-d, ch=vertical?y-d:y;
    double k=Math.Min(ch/204,available/226);
    double span=available/k-38;
    ctrl.RenderTransform=new ScaleTransform(k,k);
    ctrl.Margin=new Thickness((vertical?0:d)+16*k,(vertical?d:0)+(ch-204*k)/2,0,0);
    foreach(string id in new[]{"title","artist","bar","elapsed","prev"})Canvas.SetLeft(E<FrameworkElement>(id),0);
    foreach(string id in new[]{"title","artist","bar"})E<FrameworkElement>(id).Width=span;
    var total=E<TextBlock>("total");Canvas.SetRight(total,double.NaN);Canvas.SetLeft(total,span-76);total.Width=76;total.TextAlignment=TextAlignment.Right;
    Canvas.SetLeft(E<Button>("next"),span-54);Canvas.SetLeft(E<Button>("play"),span/2-30);
    SetPosition(w.Left,w.Top);
}
public void SyncVisibility(){
if(!Enabled){if(w.IsVisible)w.Hide();return;}
if(moving && System.Windows.Input.Mouse.LeftButton==System.Windows.Input.MouseButtonState.Pressed)return;
int free=0;foreach(int x in new[]{4,220,435})foreach(int y in new[]{4,103,201}){
var root=GetAncestor(WindowFromPoint(new System.Drawing.Point((int)((w.Left+x*w.Width/440)*scale),(int)((w.Top+y*w.Height/206)*scale))),2);
if(root==hwnd){free++;continue;}var b=new System.Text.StringBuilder(128);GetClassName(root,b,128);
if(b.ToString()=="Progman" || b.ToString()=="WorkerW")free++;else if(x==220 && y==103){if(w.IsVisible)w.Hide();return;}
}
if(free<(DesktopWatch.Active?6:9)){if(w.IsVisible)w.Hide();return;}bool show=!w.IsVisible || w.WindowState==WindowState.Minimized;if(show){w.WindowState=WindowState.Normal;w.Show();}if(show || DesktopWatch.Refresh)DesktopWatch.Restore(hwnd);
}
async void Command(int n,double fraction=0){
try{var s=manager.GetCurrentSession();if(s==null)return;
bool ok=await Verse.Read(n==-1?s.TrySkipPreviousAsync():n==1?s.TrySkipNextAsync():n==2?s.TryChangePlaybackPositionAsync((long)(length*fraction*10000000)):s.TryTogglePlayPauseAsync());
if(!ok)E<TextBlock>("artist").Text="Команда недоступна";Update();}catch{}
}
static string Clock(double t){return ((int)t/60)+":"+((int)t%60).ToString("00");}
async void Update(){
if(busy)return;busy=true;
try{
if(manager==null)manager=await Verse.Read(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
var s=manager.GetCurrentSession();
if(s==null){if(key!=""){key="";Reset();}return;}
var p=await Verse.Read(s.TryGetMediaPropertiesAsync());var info=s.GetPlaybackInfo();var t=s.GetTimelineProperties();
bool on=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
if(on!=playing){playing=on;E<Button>("play").Content=on?"\uE769":"\uE768";
var r=(RotateTransform)E<Grid>("disc").RenderTransform;
if(on)r.BeginAnimation(RotateTransform.AngleProperty,new System.Windows.Media.Animation.DoubleAnimation(r.Angle,r.Angle+360,TimeSpan.FromSeconds(24)){RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever});
else{double angle=r.Angle;r.BeginAnimation(RotateTransform.AngleProperty,null);r.Angle=angle;}}
length=t.EndTime.TotalSeconds;double pos=t.Position.TotalSeconds;
if(on && t.LastUpdatedTime.Year>2000)pos+=Math.Max(0,(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds)*(info.PlaybackRate??1);
pos=Math.Max(0,Math.Min(length,pos));E<Border>("fill").Width=length>0?E<Grid>("bar").Width*pos/length:0;E<TextBlock>("elapsed").Text=Clock(pos);E<TextBlock>("total").Text=Clock(length);
string id=p.Title+"|"+p.Artist;if(id==key)return;key=id;
var parts=Regex.Split(p.Title??"",@"\s+[-–—]\s+");
var title=E<TextBlock>("title");title.Text=parts.Length==2?parts[1]:p.Title;title.ToolTip=p.Title;
var artist=E<TextBlock>("artist");artist.Text=parts.Length==2?parts[0]:Regex.Replace(p.Artist??""," - Topic$","");artist.ToolTip=artist.Text;
Art(null);if(p.Thumbnail==null)return;
var stream=await Verse.Read(p.Thumbnail.OpenReadAsync());
using(stream){
if(stream.Size>8000000)return;
using(var reader=new DataReader(stream)){
uint n=await Verse.Read(reader.LoadAsync((uint)stream.Size));byte[] bytes=new byte[n];reader.ReadBytes(bytes);
var img=new BitmapImage();img.BeginInit();img.StreamSource=new System.IO.MemoryStream(bytes);img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=320;img.EndInit();img.Freeze();Art(img);
}}
}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}finally{busy=false;}
}
void Art(BitmapSource img){
E<TextBlock>("note").Visibility=img==null?System.Windows.Visibility.Visible:System.Windows.Visibility.Hidden;
E<System.Windows.Shapes.Ellipse>("cover").Fill=img==null?(Brush)new SolidColorBrush(Color.FromRgb(135,85,120)):new ImageBrush(img){Stretch=Stretch.UniformToFill};
if(img==null){E<System.Windows.Shapes.Rectangle>("blur").Fill=null;return;}
var small=new TransformedBitmap(img,new ScaleTransform(8.0/img.PixelWidth,6.0/img.PixelHeight));
E<System.Windows.Shapes.Rectangle>("blur").Fill=new ImageBrush(small);
}
void Reset(){Art(null);E<TextBlock>("title").Text="YouTube";E<TextBlock>("artist").Text="Включи музыку";E<Border>("fill").Width=0;E<TextBlock>("elapsed").Text=E<TextBlock>("total").Text="0:00";E<Button>("play").Content="\uE768";playing=false;((RotateTransform)E<Grid>("disc").RenderTransform).BeginAnimation(RotateTransform.AngleProperty,null);}
}
