using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
class VersePanel {
    DeskClock clock;Player player;DesktopLyrics lyrics;
    Window w; Canvas map;TextBlock hint;Button color;
    int[] sizes={100,100,100};bool[] enabled={true,true,true};string tint="#FFFFFF";
    string file=System.IO.Path.ChangeExtension(Forms.Application.ExecutablePath,".widgets");
    const string channel=@"Local\VersePreferencesOpen";
    System.Threading.EventWaitHandle signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,channel);
    public static void Signal(){try{using(var e=System.Threading.EventWaitHandle.OpenExisting(channel))e.Set();}catch{}}
    string[] names={"Часы","Плеер","Текст песни"};
    static Brush B(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
    static TextBlock T(string s,double size,string fg="#FAF9FF"){return new TextBlock{Text=s,FontSize=size,Foreground=B(fg),VerticalAlignment=VerticalAlignment.Center};}
    static Button Btn(string s){return new Button{Content=s,Cursor=Cursors.Hand,Padding=new Thickness(10,5,10,5),Background=B("#39364C"),Foreground=Brushes.White,BorderThickness=new Thickness(0)};}
    Verse instance; public VersePanel(DeskClock c,Player p,DesktopLyrics l,Forms.ContextMenuStrip menu,Forms.NotifyIcon tray,Verse app){instance=app;
        clock=c;player=p;lyrics=l;
        try{
            var a=System.IO.File.ReadAllText(file).Split(';');
            for(int i=0;i<3;i++){sizes[i]=Math.Max(50,Math.Min(200,int.Parse(a[i])));enabled[i]=bool.Parse(a[i+3]);}
            if(System.Text.RegularExpressions.Regex.IsMatch(a[6],"^#[0-9A-Fa-f]{6}$"))tint=a[6];
        }catch{}
        sizes[0]=clock.Percent;heights=(int[])sizes.Clone();heights[0]=clock.High;try{var cfg=System.IO.File.ReadAllText(file).Split(';');if(cfg.Length>=10)for(int j=1;j<=2;j++)heights[j]=Math.Max(50,Math.Min(200,int.Parse(cfg[7+j])));}catch{}clock.Colorize(tint);player.Resize(sizes[1],heights[1]);lyrics.Percent=sizes[2];lyrics.HeightPercent=heights[2];Apply();
        var open=new Forms.ToolStripMenuItem("Настройки Verse…");open.Click+=(o,e)=>Open();
        menu.Items.Insert(0,open);menu.Items.Insert(1,new Forms.ToolStripSeparator());
        tray.MouseClick+=(o,e)=>{if(e.Button==Forms.MouseButtons.Left)Open();};
        var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        tick.Tick+=(o,e)=>{if(signal.WaitOne(0))Open();};tick.Start();
    }
    void Apply(){clock.Enabled=enabled[0];player.Enabled=enabled[1];lyrics.Enabled=enabled[2];}
    void Save(){
        Apply();try{System.IO.File.WriteAllText(file,string.Join(";",sizes)+";"+string.Join(";",enabled)+";"+tint+";"+string.Join(";",heights));}
        catch{hint.Text="Не удалось записать настройки";return;}
        hint.Text="✓   Сохранено";
    }
    void Tint(string s){tint=s;clock.Colorize(s);color.Content=s;Save();Draw();}
    int[] heights={100,100,100};
    int selected=0;
    StackPanel options;
    Button[] tabs=new Button[3];
    string[] icons={"\uE823","\uE8D6","\uE8C4"};
    static Border Round(UIElement child,string bg,int radius,int pad){
        return new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};
    }
    static Button ActionButton(string label){
        var b=Btn(label);b.FontSize=13;b.FontWeight=FontWeights.SemiBold;
        b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='box' CornerRadius='9' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='Opacity' Value='.76'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        return b;
    }
    public void Open(){
        if(w!=null){if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;w.Activate();return;}
        sizes[0]=clock.Percent;heights[0]=clock.High;
        var area=SystemParameters.WorkArea;
        w=new Window{Title="Verse  ·  Настройки",Width=Math.Min(986,area.Width-12),Height=Math.Min(616,area.Height-12),WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=B("#10121B"),FontFamily=new FontFamily("Segoe UI"),ResizeMode=ResizeMode.CanMinimize};
        w.Closed+=(o,e)=>{w=null;map=null;};
        var root=new StackPanel{Width=968,Height=576,Background=B("#10121B")};
        w.Content=new Viewbox{Child=root};
        var header=new DockPanel{Margin=new Thickness(26,20,26,20)};
        var logo=new System.Windows.Media.Imaging.BitmapImage();
        using(var stream=typeof(VersePanel).Assembly.GetManifestResourceStream("brand.png")){
            logo.BeginInit();logo.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;logo.StreamSource=stream;logo.EndInit();logo.Freeze();}
        w.Icon=logo;
        header.Children.Add(new Image{Source=logo,Width=42,Height=42});        var title=T("Verse",25);title.Margin=new Thickness(12,0,0,0);title.FontWeight=FontWeights.Bold;header.Children.Add(title);
        var desc=T("  /  Виджеты",19,"#A9ADC1");header.Children.Add(desc);
        hint=T("✓   Автосохранение",13,"#89DBBF");hint.HorizontalAlignment=HorizontalAlignment.Right;header.Children.Add(hint);
        root.Children.Add(header);
        var main=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(26,0,26,0)};root.Children.Add(main);
        var left=new StackPanel{Width=550};main.Children.Add(left);
        var bar=new DockPanel{Margin=new Thickness(0,0,0,14)};left.Children.Add(bar);
        for(int j=0;j<3;j++){
            int i=j;var b=ActionButton("");b.Width=i==2?190:170;b.Height=45;b.Margin=new Thickness(0,0,i==2?0:10,0);
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            var icon=T(icons[i],16);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.Margin=new Thickness(0,0,9,0);line.Children.Add(icon);line.Children.Add(T(names[i],15));
            b.Content=line;tabs[i]=b;bar.Children.Add(b);b.Click+=(o,e)=>Select(i);
        }
        double k=Math.Min(550/area.Width,314/area.Height);
        map=new Canvas{Width=area.Width*k,Height=area.Height*k,ClipToBounds=true};
        map.Clip=new RectangleGeometry(new Rect(0,0,map.Width,map.Height),15,15);
        var frame=Round(map,"#181A25",15,0);frame.Height=314;left.Children.Add(frame);
        var tip=T("Перетащите виджет на схеме, чтобы изменить его положение",13,"#A9ADC1");tip.Margin=new Thickness(2,16,0,0);left.Children.Add(tip);
        options=new StackPanel();
        var card=Round(options,"#1C1F2D",18,22);card.Width=346;card.Height=466;card.Margin=new Thickness(20,0,0,0);main.Children.Add(card);
        Select(selected);w.Show();w.Activate();
    }
    void Select(int i){
        selected=i;options.Children.Clear();
        for(int j=0;j<3;j++){
            bool active=i==j;tabs[j].Background=B(active?"#BEABFF":"#222635");
            foreach(TextBlock t in ((StackPanel)tabs[j].Content).Children)t.Foreground=B(active?"#201638":"#D3D6E6");
        }
        var top=new DockPanel();options.Children.Add(top);
        var toggle=ActionButton(enabled[i]?"Включён":"Скрыт");toggle.Background=B(enabled[i]?"#24443F":"#34364A");toggle.Foreground=B(enabled[i]?"#95ECD0":"#C9CDE0");
        toggle.Content=enabled[i]?"●  Видно":"○  Скрыто";toggle.Click+=(o,e)=>{enabled[i]=!enabled[i];Save();Select(i);};DockPanel.SetDock(toggle,Dock.Right);top.Children.Add(toggle);
        var name=T(names[i],22);name.FontWeight=FontWeights.SemiBold;top.Children.Add(name);
        Axis(i,false);Axis(i,true);
        var reset=ActionButton("Вернуть размер 100 × 100 %");reset.Margin=new Thickness(0,18,0,0);reset.Height=34;reset.Background=B("#303448");reset.Foreground=B("#DFD7FF");
        reset.Click+=(o,e)=>{sizes[i]=heights[i]=100;Change(i);Select(i);};options.Children.Add(reset);
        options.Children.Add(new Border{Background=B("#36394B"),Height=1,Margin=new Thickness(0,20,0,14)});
        if(i==0){
            var row=new DockPanel();options.Children.Add(row);
            color=ActionButton(tint);color.ToolTip="Выбрать свой цвет";DockPanel.SetDock(color,Dock.Right);row.Children.Add(color);row.Children.Add(T("Цвет часов",15));
            color.Click+=(o,e)=>{using(var d=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(tint)})if(d.ShowDialog()==Forms.DialogResult.OK){Tint("#"+(d.Color.ToArgb()&0xffffff).ToString("X6"));Select(0);}};
            var palette=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,0)};options.Children.Add(palette);
            foreach(string hex in new[]{"#FFFFFF","#171722","#BBA2FF","#8CD5FF","#86F0CF","#FFD48F","#FF99B6","#FF826D"}){
                var ring=Round(new Ellipse{Fill=B(hex),Width=22,Height=22},"Transparent",20,3);
                ring.BorderBrush=B(hex==tint?"#FFFFFF":"Transparent");ring.BorderThickness=new Thickness(1.5);ring.Margin=new Thickness(0,0,5,0);ring.Cursor=Cursors.Hand;
                ring.MouseLeftButtonDown+=(o,e)=>{Tint(hex);Select(0);};palette.Children.Add(ring);
            }
            var langRow=new DockPanel{Margin=new Thickness(0,14,0,0)};
            var lang=ActionButton(DeskClock.Names[clock.Language]+"   ▾");
            lang.Width=158;lang.ToolTip="Язык дня недели и месяца";
            var list=new ContextMenu{MaxHeight=390,MinWidth=158,Background=B("#25283A"),Foreground=Brushes.White};
            for(int j=0;j<DeskClock.Names.Length;j++){
                int index=j;
                var choice=new MenuItem{Header=DeskClock.Names[j],IsChecked=clock.Language==j};
                choice.Click+=(o,e)=>{clock.SetLanguage(index);Select(0);};
                list.Items.Add(choice);
            }
            lang.Click+=(o,e)=>{list.PlacementTarget=lang;list.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;list.IsOpen=true;};
            DockPanel.SetDock(lang,Dock.Right);langRow.Children.Add(lang);langRow.Children.Add(T("Язык даты",15));options.Children.Add(langRow);
        }else{
            if(i==2){
                var voice=ActionButton(instance.VoiceEnabled?"Поиск вокала   ·   Включён":"Поиск вокала   ·   Выключен");
                voice.ToolTip="Локальный анализ звука компьютера в начале записи. Без микрофона и сохранения аудио.";
                voice.Background=B(instance.VoiceEnabled?"#24443F":"#303448");
                voice.Foreground=B(instance.VoiceEnabled?"#95ECD0":"#DFD7FF");
                voice.Click+=(o,e)=>{instance.ToggleVoice();Select(2);};
                options.Children.Add(voice);
                var help=T("Анализ звука на этом ПК только в начале песни. Звук не сохраняется.",13,"#B3B8D1");
                help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,8,0,0);options.Children.Add(help);
                var id=instance.ManualKey;
                if(id.Length>0){
                    var undo=ActionButton("Вернуть автоподбор для песни");
                    undo.Margin=new Thickness(0,6,0,0);undo.ToolTip=id.Split('|')[0];
                    undo.Click+=(o,e)=>{instance.RestoreAuto(id);Select(2);};
                    options.Children.Add(undo);
                }
                Draw();return;
            }
            options.Children.Add(T(i==1?"Компоновка":"Перенос строк",16));
            var note=T(i==1?"В узком плеере пластинка находится над кнопками, в широком — слева.":"Увеличьте ширину для длинных строк. Высота меняет размер шрифта и интервал.",14,"#B3B8D1");
            note.TextWrapping=TextWrapping.Wrap;note.Margin=new Thickness(0,9,0,0);options.Children.Add(note);
        }
        Draw();
    }
    void Change(int i){
        if(i==0){clock.High=heights[0];clock.Resize(sizes[0],true);}
        else if(i==1)player.Resize(sizes[i],heights[i]);
        else lyrics.Resize(sizes[i],heights[i]);
        Save();Draw();
    }
    void Axis(int i,bool vertical){
        var list=vertical?heights:sizes;var row=new DockPanel{Margin=new Thickness(0,20,0,7)};
        var val=T(list[i]+" %",15,"#D3C2FF");val.FontWeight=FontWeights.SemiBold;DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(T(vertical?"Высота":"Ширина",15));options.Children.Add(row);
        var slide=new Slider{Height=21,Minimum=50,Maximum=200,TickFrequency=5,SmallChange=5,IsSnapToTickEnabled=true,Value=list[i],IsMoveToPointEnabled=true,Cursor=Cursors.Hand};
        slide.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'><Grid><Border Height='5' Background='#40445B' CornerRadius='3'/><Track Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate><Border Background='#B69AFB' Height='5' CornerRadius='3'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton><Track.Thumb><Thumb Width='18' Height='18'><Thumb.Template><ControlTemplate><Ellipse Fill='#F3EFFF' Stroke='#B69AFB' StrokeThickness='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Opacity='0'/></Track.IncreaseRepeatButton></Track></Grid></ControlTemplate>");
        slide.ValueChanged+=(o,e)=>{list[i]=(int)slide.Value;val.Text=list[i]+" %";Change(i);};options.Children.Add(slide);
    }
    void Scene(){
        map.Background=new LinearGradientBrush{StartPoint=new Point(.5,0),EndPoint=new Point(.5,1),GradientStops=new GradientStopCollection{new GradientStop(Color.FromRgb(28,33,76),0),new GradientStop(Color.FromRgb(97,91,158),.47),new GradientStop(Color.FromRgb(234,151,156),.8)}};
        var r=new Random(44);double width=map.Width,h=map.Height;
        for(int j=0;j<50;j++){var star=new Ellipse{Width=1.5,Height=1.5,Fill=Brushes.White,Opacity=.25+r.NextDouble()*.6};Canvas.SetLeft(star,r.NextDouble()*width);Canvas.SetTop(star,r.NextDouble()*h*.5);map.Children.Add(star);}
        var sun=new Ellipse{Width=52,Height=52,Fill=B("#FFDECC")};Canvas.SetLeft(sun,width*.23);Canvas.SetTop(sun,h*.45);map.Children.Add(sun);
        for(int n=0;n<3;n++){
            var ridge=new Polygon{Fill=B(new[]{"#595184","#383860","#212641"}[n])};ridge.Points.Add(new Point(0,h));
            for(int j=0;j<=32;j++){double x=j/32.0;ridge.Points.Add(new Point(x*width,h*(.61+.105*n+.078*Math.Sin(8*x+1.8*n)+.04*Math.Cos(15*x+n)+.045*r.NextDouble())));}
            ridge.Points.Add(new Point(width,h));map.Children.Add(ridge);
        }
    }

    void Draw(){
        if(map==null)return;
        map.Children.Clear();Scene();var area=SystemParameters.WorkArea;double k=map.Width/area.Width;
        for(int i=0;i<3;i++)if(enabled[i])Tile(i,i==0?clock.Box:i==1?player.Box:lyrics.Box,k,area);
    }
    void Tile(int i,Rect rect,double k,Rect area){
        var text=T(i==0?DateTime.Now.ToString("HH:mm"):names[i],13,i==0?tint:"#FFFFFF");
        text.HorizontalAlignment=HorizontalAlignment.Center;text.FontWeight=FontWeights.SemiBold;
        var tile=new Border{Width=rect.Width*k,Height=rect.Height*k,BorderBrush=B(i==selected?"#F7E9FF":"#8BDAD9FF"),BorderThickness=new Thickness(i==selected?2:1),Background=B(i==1?"#C87A6089":"#AC292442"),CornerRadius=new CornerRadius(6),Child=new Viewbox{Child=text,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(2)},Cursor=Cursors.SizeAll,ToolTip=names[i]};
        map.Children.Add(tile);Canvas.SetLeft(tile,(rect.X-area.X)*k);Canvas.SetTop(tile,(rect.Y-area.Y)*k);
        Point anchor=new Point();
        tile.MouseLeftButtonDown+=(o,e)=>{anchor=e.GetPosition(tile);tile.CaptureMouse();Panel.SetZIndex(tile,5);};
        tile.MouseMove+=(o,e)=>{if(!tile.IsMouseCaptured)return;var pt=e.GetPosition(map);
            Canvas.SetLeft(tile,Math.Max(0,Math.Min(map.Width-tile.Width,pt.X-anchor.X)));
            Canvas.SetTop(tile,Math.Max(0,Math.Min(map.Height-tile.Height,pt.Y-anchor.Y)));};
        tile.MouseLeftButtonUp+=(o,e)=>{if(!tile.IsMouseCaptured)return;tile.ReleaseMouseCapture();
            double x=area.X+Canvas.GetLeft(tile)/k,y=area.Y+Canvas.GetTop(tile)/k;
            if(i==0)clock.SetPosition(x,y);else if(i==1)player.SetPosition(x,y);else lyrics.SetPosition(x,y);
            Save();Select(i);};
    }
}
