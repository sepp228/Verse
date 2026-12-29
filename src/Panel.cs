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
    string[] names;
    static Brush B(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
    static TextBlock T(string s,double size,string fg="#FAF9FF"){return new TextBlock{Text=s,FontSize=size,Foreground=B(fg),VerticalAlignment=VerticalAlignment.Center};}
    static Button Btn(string s){return new Button{Content=s,Cursor=Cursors.Hand,Padding=new Thickness(10,5,10,5),Background=B("#39364C"),Foreground=Brushes.White,BorderThickness=new Thickness(0)};}
    Verse instance; public VersePanel(DeskClock c,Player p,DesktopLyrics l,Forms.ContextMenuStrip menu,Forms.NotifyIcon tray,Verse app){instance=app;
        clock=c;Ui.Language=c.Language;
        var labels=new System.Collections.Generic.Dictionary<Forms.ToolStripItem,System.Func<string>>();
        foreach(Forms.ToolStripItem item in menu.Items){
            switch(item.Text){
                case "Показать пример": labels[item]=()=>Ui.Example;break;
                case "Выбрать текст песни…": labels[item]=()=>Ui.Browse;break;
                case "Вернуть поиск в LRCLIB": labels[item]=()=>Ui.Search;break;
                case "Синхронизировать по строке": labels[item]=()=>Ui.Sync;break;
                case "Текст раньше на 1 с": labels[item]=()=>Ui.Earlier;break;
                case "Текст позже на 1 с": labels[item]=()=>Ui.Later;break;
                case "Вернуть автоподбор": labels[item]=()=>Ui.Undo;break;
                case "Обновить текст": labels[item]=()=>Ui.Refresh;break;
                case "Выйти из Verse": labels[item]=()=>Ui.Exit;break;
            }
        }
        menu.Opening+=(o,e)=>{foreach(var pair in labels)pair.Key.Text=pair.Value();};player=p;lyrics=l;
        try{
            var a=System.IO.File.ReadAllText(file).Split(';');
            for(int i=0;i<3;i++){sizes[i]=Math.Max(50,Math.Min(200,int.Parse(a[i])));enabled[i]=bool.Parse(a[i+3]);}
            if(System.Text.RegularExpressions.Regex.IsMatch(a[6],"^#[0-9A-Fa-f]{6}$"))tint=a[6];
        }catch{}
        sizes[0]=clock.Percent;heights=(int[])sizes.Clone();heights[0]=clock.High;try{var cfg=System.IO.File.ReadAllText(file).Split(';');if(cfg.Length>=10)for(int j=1;j<=2;j++)heights[j]=Math.Max(50,Math.Min(200,int.Parse(cfg[7+j])));}catch{}clock.Colorize(tint);player.Resize(sizes[1],heights[1]);lyrics.Percent=sizes[2];lyrics.HeightPercent=heights[2];Apply();
        var open=new Forms.ToolStripMenuItem("Настройки Verse…");menu.Opening+=(o,e)=>open.Text=Ui.Settings+" Verse…";open.Click+=(o,e)=>Open();
        menu.Items.Insert(0,open);menu.Items.Insert(1,new Forms.ToolStripSeparator());
        tray.MouseClick+=(o,e)=>{if(e.Button==Forms.MouseButtons.Left)Open();};
        var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        tick.Tick+=(o,e)=>{if(signal.WaitOne(0))Open();};tick.Start();
    }
    void Apply(){clock.Enabled=enabled[0];player.Enabled=enabled[1];lyrics.Enabled=enabled[2];}
    void Save(){
        Apply();try{System.IO.File.WriteAllText(file,string.Join(";",sizes)+";"+string.Join(";",enabled)+";"+tint+";"+string.Join(";",heights));}
        catch{hint.Text=Ui.SaveError;return;}
        hint.Text="✓   "+Ui.Saved;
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
        BuildPanel();w.Show();w.Activate();
    }
    void BuildPanel(){
        var area=SystemParameters.WorkArea;
        names=new[]{Ui.Clock,Ui.Player,Ui.Lyrics};
        w.Title="Verse  ·  "+Ui.Settings;
        var root=new StackPanel{Width=968,Height=576,Background=B("#10121B")};
        w.Content=new Viewbox{Child=root};
        var header=new DockPanel{Margin=new Thickness(26,20,26,20)};
        var logo=new System.Windows.Media.Imaging.BitmapImage();
        using(var stream=typeof(VersePanel).Assembly.GetManifestResourceStream("brand.png")){
            logo.BeginInit();logo.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;logo.StreamSource=stream;logo.EndInit();logo.Freeze();}
        w.Icon=logo;
        header.Children.Add(new Image{Source=logo,Width=42,Height=42});        var title=T("Verse",25);title.Margin=new Thickness(12,0,0,0);title.FontWeight=FontWeights.Bold;header.Children.Add(title);
        var desc=T("  /  "+Ui.Widgets,19,"#A9ADC1");header.Children.Add(desc);
        hint=T("✓   "+Ui.AutoSave,13,"#89DBBF");hint.HorizontalAlignment=HorizontalAlignment.Right;header.Children.Add(hint);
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
        var tip=T(Ui.Drag,13,"#A9ADC1");tip.Margin=new Thickness(2,16,0,0);left.Children.Add(tip);
        options=new StackPanel();
        var card=Round(options,"#1C1F2D",18,22);card.Width=346;card.Height=466;card.Margin=new Thickness(20,0,0,0);main.Children.Add(card);
        Select(selected);
    }
    void Select(int i){
        selected=i;options.Children.Clear();
        for(int j=0;j<3;j++){
            bool active=i==j;tabs[j].Background=B(active?"#BEABFF":"#222635");
            foreach(TextBlock t in ((StackPanel)tabs[j].Content).Children)t.Foreground=B(active?"#201638":"#D3D6E6");
        }
        var top=new DockPanel();options.Children.Add(top);
        var toggle=ActionButton(enabled[i]?Ui.On:Ui.Hidden);toggle.Background=B(enabled[i]?"#24443F":"#34364A");toggle.Foreground=B(enabled[i]?"#95ECD0":"#C9CDE0");
        toggle.Content=enabled[i]?"●  "+Ui.Visible:"○  "+Ui.Hidden;toggle.Click+=(o,e)=>{enabled[i]=!enabled[i];Save();Select(i);};DockPanel.SetDock(toggle,Dock.Right);top.Children.Add(toggle);
        var name=T(names[i],22);name.FontWeight=FontWeights.SemiBold;top.Children.Add(name);
        Axis(i,false);Axis(i,true);
        var reset=ActionButton(Ui.Reset+" 100 × 100 %");reset.Margin=new Thickness(0,18,0,0);reset.Height=34;reset.Background=B("#303448");reset.Foreground=B("#DFD7FF");
        reset.Click+=(o,e)=>{sizes[i]=heights[i]=100;Change(i);Select(i);};options.Children.Add(reset);
        options.Children.Add(new Border{Background=B("#36394B"),Height=1,Margin=new Thickness(0,20,0,14)});
        if(i==0){
            var row=new DockPanel();options.Children.Add(row);
            color=ActionButton(tint);color.ToolTip=Ui.Choose;DockPanel.SetDock(color,Dock.Right);row.Children.Add(color);row.Children.Add(T(Ui.Color,15));
            color.Click+=(o,e)=>{using(var d=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(tint)})if(d.ShowDialog()==Forms.DialogResult.OK){Tint("#"+(d.Color.ToArgb()&0xffffff).ToString("X6"));Select(0);}};
            var palette=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,0)};options.Children.Add(palette);
            foreach(string hex in new[]{"#FFFFFF","#171722","#BBA2FF","#8CD5FF","#86F0CF","#FFD48F","#FF99B6","#FF826D"}){
                var ring=Round(new Ellipse{Fill=B(hex),Width=22,Height=22},"Transparent",20,3);
                ring.BorderBrush=B(hex==tint?"#FFFFFF":"Transparent");ring.BorderThickness=new Thickness(1.5);ring.Margin=new Thickness(0,0,5,0);ring.Cursor=Cursors.Hand;
                ring.MouseLeftButtonDown+=(o,e)=>{Tint(hex);Select(0);};palette.Children.Add(ring);
            }
            var langRow=new DockPanel{Margin=new Thickness(0,14,0,0)};
            var lang=ActionButton(DeskClock.Names[clock.Language]+"   ▾");
            lang.Width=158;lang.ToolTip=Ui.LanguageLabel;
            var list=new ContextMenu{MaxHeight=390,MinWidth=158,Background=B("#25283A"),Foreground=Brushes.White};
            for(int j=0;j<DeskClock.Names.Length;j++){
                int index=j;
                var choice=new MenuItem{Header=DeskClock.Names[j],IsChecked=clock.Language==j};
                choice.Click+=(o,e)=>{clock.SetLanguage(index);Ui.Language=clock.Language;BuildPanel();};
                list.Items.Add(choice);
            }
            lang.Click+=(o,e)=>{list.PlacementTarget=lang;list.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;list.IsOpen=true;};
            DockPanel.SetDock(lang,Dock.Right);langRow.Children.Add(lang);langRow.Children.Add(T(Ui.LanguageLabel,15));options.Children.Add(langRow);
        }else{
            if(i==2){
                var voice=ActionButton(instance.VoiceEnabled?Ui.Voice+" · "+Ui.On:Ui.Voice+" · "+Ui.Off);
                voice.ToolTip=Ui.Audio;
                voice.Background=B(instance.VoiceEnabled?"#24443F":"#303448");
                voice.Foreground=B(instance.VoiceEnabled?"#95ECD0":"#DFD7FF");
                voice.Click+=(o,e)=>{instance.ToggleVoice();Select(2);};
                options.Children.Add(voice);
                var help=T(Ui.Audio,13,"#B3B8D1");
                help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,8,0,0);options.Children.Add(help);
                var id=instance.ManualKey;
                if(id.Length>0){
                    var undo=ActionButton(Ui.Undo);
                    undo.Margin=new Thickness(0,6,0,0);undo.ToolTip=id.Split('|')[0];
                    undo.Click+=(o,e)=>{instance.RestoreAuto(id);Select(2);};
                    options.Children.Add(undo);
                }
                Draw();return;
            }
            options.Children.Add(T(i==1?Ui.Layout:Ui.Wrap,16));
            var note=T(i==1?Ui.Record:Ui.Lines,14,"#B3B8D1");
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
        var val=T(list[i]+" %",15,"#D3C2FF");val.FontWeight=FontWeights.SemiBold;DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(T(vertical?Ui.Height:Ui.Width,15));options.Children.Add(row);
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

// Rows follow DeskClock.Codes. Keep labels together so switching languages needs no disk access.
static class Ui {
    public static int Language;
    static readonly string[][] labels={
        "Часы|Плеер|Текст песни|Настройки|Виджеты|Автосохранение|Сохранено|Ошибка сохранения|Перетащи виджет на схеме, чтобы переместить его|Видно|Скрыто|Сбросить размер|Выбрать цвет|Цвет часов|Язык|Поиск вокала|Вкл|Выкл|Звук ПК анализируется локально в начале песни. Без микрофона и записи.|Вернуть автоподбор|Компоновка|Перенос строк|В узком плеере пластинка над кнопками, в широком — слева.|Ширина задаёт длину строки, высота — размер текста и интервал.|Высота|Ширина|Показать пример|Переместить|Закрепить|Размер|Выбрать текст песни…|Вернуть поиск в LRCLIB|Синхронизировать по строке|Текст раньше на 1 с|Текст позже на 1 с|Обновить текст|Выйти из Verse|Нет активного текста|Эта запись|Авто|без сдвига|Какая строка началась в|Пауза|Поиск текста…|Текст не найден|Нет воспроизведения|Таймкоды|Приблизительно|Ищу начало вокала|Подстроено по вокалу|Файл|Кэш|Ошибка сети|Нет строк".Split('|'),
        "Clock|Player|Lyrics|Settings|Widgets|Autosave|Saved|Save failed|Drag a widget on the preview to move it|Visible|Hidden|Reset size|Choose color|Clock color|Language|Vocal detection|On|Off|PC audio is analyzed locally at the start of a song. No microphone or recording.|Reset auto-sync|Layout|Line wrapping|The record sits above the controls in a narrow player and to the left in a wide one.|Width sets line length. Height adjusts font size and spacing.|Height|Width|Show example|Move|Lock|Size|Choose lyrics…|Search LRCLIB again|Sync by line|Lyrics 1 s earlier|Lyrics 1 s later|Refresh lyrics|Exit Verse|No active lyrics|This track|Auto|no offset|Which line started at|Paused|Finding lyrics…|Lyrics not found|Nothing playing|Timestamps|Approximate|Detecting vocals|Synced to vocals|File|Cache|Network error|No lines".Split('|'),
        "Годинник|Плеєр|Текст пісні|Налаштування|Віджети|Автозбереження|Збережено|Помилка збереження|Перетягніть віджет на схемі, щоб перемістити його|Видно|Приховано|Скинути розмір|Вибрати колір|Колір годинника|Мова|Пошук вокалу|Увімк.|Вимк.|Звук ПК аналізується локально на початку пісні. Без мікрофона й запису.|Відновити автосинхронізацію|Компонування|Перенос рядків|У вузькому плеєрі платівка над кнопками, у широкому — ліворуч.|Ширина задає довжину рядка, висота — розмір шрифту та інтервал.|Висота|Ширина|Показати приклад|Перемістити|Закріпити|Розмір|Вибрати текст…|Шукати в LRCLIB|Синхронізувати за рядком|На 1 с раніше|На 1 с пізніше|Оновити текст|Вийти з Verse|Немає тексту|Цей трек|Авто|без зсуву|Який рядок почався о|Пауза|Пошук тексту…|Текст не знайдено|Немає відтворення|Часові мітки|Приблизно|Пошук вокалу|За вокалом|Файл|Кеш|Помилка мережі|Немає рядків".Split('|'),
        "Сәгать|Плеер|Җыр сүзләре|Көйләүләр|Виджетлар|Автосаклау|Сакланды|Саклап булмады|Виджетны схемада күчерегез|Күренә|Яшерен|Үлчәмне кайтару|Төс сайлау|Сәгать төсе|Тел|Вокалны эзләү|Кабызылган|Сүндерелгән|Җыр башында тавыш компьютерда анализлана. Микрофон кулланылмый, тавыш язылмый.|Автокөйләүне кайтару|Урнашу|Юлларны күчерү|Тар плеерда пластинка төймәләр өстендә, киңендә сулда.|Киңлек юл озынлыгын, биеклек хәреф зурлыгын һәм араны билгели.|Биеклек|Киңлек|Үрнәк күрсәтү|Күчерү|Беркетү|Үлчәм|Җыр сүзләрен сайлау…|LRCLIB аша эзләү|Юл буенча көйләү|1 с иртәрәк|1 с соңрак|Текстны яңарту|Verse программасыннан чыгу|Текст юк|Бу җыр|Авто|тайпылыш юк|Кайсы юл башланды|Пауза|Текст эзләү…|Текст табылмады|Музыка юк|Вакыт билгеләре|Якынча|Вокал эзләү|Вокал буенча|Файл|Кэш|Челтәр хатасы|Юллар юк".Split('|'),
        "Сағат|Ойнатқыш|Ән мәтіні|Баптаулар|Виджеттер|Автосақтау|Сақталды|Сақтау қатесі|Виджетті сызбада сүйреп жылжытыңыз|Көрінеді|Жасырын|Өлшемді қайтару|Түс таңдау|Сағат түсі|Тіл|Вокалды іздеу|Қосулы|Өшірулі|Ән басында дыбыс компьютерде талданады. Микрофон қолданылмайды, дыбыс жазылмайды.|Автобаптауды қайтару|Орналасуы|Жол тасымалы|Тар ойнатқышта диск жоғарыда, кеңінде сол жақта.|Ені жол ұзындығын, биіктігі қаріп өлшемі мен аралығын өзгертеді.|Биіктігі|Ені|Мысал көрсету|Жылжыту|Бекіту|Өлшем|Мәтінді таңдау…|LRCLIB арқылы іздеу|Жол бойынша реттеу|1 с ертерек|1 с кейін|Мәтінді жаңарту|Verse қолданбасынан шығу|Мәтін жоқ|Осы ән|Авто|ығысу жоқ|Қай жол басталды|Кідіріс|Мәтін іздеу…|Мәтін табылмады|Ән ойнатылмайды|Уақыт белгілері|Шамамен|Вокалды іздеу|Вокал бойынша|Файл|Кэш|Желі қатесі|Жолдар жоқ".Split('|'),
        "Uhr|Player|Songtext|Einstellungen|Widgets|Automatisch speichern|Gespeichert|Speichern fehlgeschlagen|Ziehe ein Widget in der Vorschau an die gewünschte Stelle|Sichtbar|Versteckt|Größe zurücksetzen|Farbe wählen|Uhrfarbe|Sprache|Gesang erkennen|Ein|Aus|Lokale Tonanalyse bei Liedbeginn. Kein Mikrofon, keine Aufnahme.|Automatik wiederherstellen|Layout|Zeilenumbruch|Im schmalen Player liegt die Platte über den Tasten, im breiten links.|Die Breite bestimmt die Zeilenlänge, die Höhe Schriftgröße und Abstand.|Höhe|Breite|Beispiel anzeigen|Verschieben|Fixieren|Größe|Songtext wählen…|Mit LRCLIB suchen|Nach Zeile synchronisieren|1 s früher|1 s später|Songtext aktualisieren|Verse beenden|Kein Songtext|Dieser Titel|Auto|kein Versatz|Welche Zeile begann bei|Pausiert|Suche Songtext…|Kein Treffer|Keine Wiedergabe|Zeitmarken|Ungefähr|Gesang suchen|Nach Gesang|Datei|Cache|Netzwerkfehler|Keine Zeilen".Split('|'),
        "Horloge|Lecteur|Paroles|Paramètres|Widgets|Sauvegarde auto|Enregistré|Échec de sauvegarde|Déplacez le widget dans l’aperçu|Visible|Masqué|Taille initiale|Choisir une couleur|Couleur|Langue|Détection du chant|Oui|Non|Analyse locale du son du PC en début de chanson. Sans micro ni enregistrement.|Rétablir la synchro auto|Disposition|Retour à la ligne|Dans le lecteur étroit, le disque est au-dessus des boutons. Sinon, il est à gauche.|La largeur règle la longueur des lignes, la hauteur la taille du texte et son espacement.|Hauteur|Largeur|Afficher un exemple|Déplacer|Verrouiller|Taille|Choisir les paroles…|Rechercher sur LRCLIB|Synchroniser par ligne|Avancer de 1 s|Retarder de 1 s|Actualiser les paroles|Quitter Verse|Aucune parole|Ce titre|Auto|sans décalage|Quelle ligne a commencé à|Pause|Recherche…|Paroles introuvables|Aucune lecture|Horodatage|Approximation|Détection du chant|Calé sur le chant|Fichier|Cache|Erreur réseau|Aucune ligne".Split('|'),
        "Reloj|Reproductor|Letra|Ajustes|Widgets|Autoguardado|Guardado|Error al guardar|Arrastra el widget en la vista previa para moverlo|Visible|Oculto|Restaurar tamaño|Elegir color|Color del reloj|Idioma|Detección de voz|Sí|No|Análisis local del audio del PC al inicio de la canción. Sin micrófono ni grabación.|Restaurar ajuste automático|Diseño|Ajuste de líneas|En el reproductor estrecho el disco va arriba y en el ancho, a la izquierda.|El ancho ajusta las líneas y la altura cambia el tamaño y espaciado del texto.|Alto|Ancho|Mostrar ejemplo|Mover|Fijar|Tamaño|Elegir letra…|Buscar en LRCLIB|Sincronizar por línea|Adelantar 1 s|Retrasar 1 s|Actualizar letra|Salir de Verse|Sin letra|Esta pista|Auto|sin desfase|Qué línea empezó en|Pausa|Buscando letra…|Letra no encontrada|Sin reproducción|Marcas de tiempo|Aprox.|Detectando voz|Ajustado a la voz|Archivo|Caché|Error de red|Sin líneas".Split('|'),
        "Orologio|Lettore|Testo|Impostazioni|Widget|Salvataggio auto|Salvato|Errore di salvataggio|Trascina il widget nell’anteprima per spostarlo|Visibile|Nascosto|Dimensioni iniziali|Scegli colore|Colore orologio|Lingua|Rileva voce|Sì|No|Analisi locale dell’audio del PC a inizio brano. Senza microfono né registrazione.|Ripristina sincronizzazione|Disposizione|A capo|Nel lettore stretto il disco sta sopra i tasti, in quello largo a sinistra.|La larghezza regola le righe, l’altezza la dimensione e la spaziatura del testo.|Altezza|Larghezza|Mostra esempio|Sposta|Blocca|Dimensione|Scegli testo…|Cerca su LRCLIB|Sincronizza per riga|Anticipa di 1 s|Ritarda di 1 s|Aggiorna testo|Chiudi Verse|Nessun testo|Questo brano|Auto|nessuno scarto|Quale riga inizia a|Pausa|Ricerca testo…|Testo non trovato|Nessuna riproduzione|Tempi|Circa|Ricerca voce|Regolato sulla voce|File|Cache|Errore di rete|Nessuna riga".Split('|'),
        "Relógio|Player|Letra|Configurações|Widgets|Salvar automaticamente|Salvo|Erro ao salvar|Arraste o widget na prévia para movê-lo|Visível|Oculto|Restaurar tamanho|Escolher cor|Cor do relógio|Idioma|Detectar voz|Sim|Não|Análise local do áudio do PC no início da música. Sem microfone ou gravação.|Restaurar ajuste automático|Layout|Quebra de linha|No player estreito o disco fica acima dos botões e no largo, à esquerda.|A largura ajusta as linhas. A altura muda o tamanho e o espaçamento do texto.|Altura|Largura|Mostrar exemplo|Mover|Fixar|Tamanho|Escolher letra…|Buscar no LRCLIB|Sincronizar por linha|Adiantar 1 s|Atrasar 1 s|Atualizar letra|Sair do Verse|Sem letra|Esta faixa|Auto|sem atraso|Qual linha começou em|Pausa|Buscando letra…|Letra não encontrada|Nada tocando|Tempos|Aprox.|Detectando voz|Ajustado à voz|Arquivo|Cache|Erro de rede|Sem linhas".Split('|'),
        "Saat|Oynatıcı|Şarkı sözleri|Ayarlar|Widget’lar|Otomatik kaydet|Kaydedildi|Kayıt başarısız|Taşımak için önizlemede widget’ı sürükleyin|Görünür|Gizli|Boyutu sıfırla|Renk seç|Saat rengi|Dil|Vokal algılama|Açık|Kapalı|Şarkı başında ses bilgisayarda analiz edilir. Mikrofon kullanılmaz, ses kaydedilmez.|Otomatik ayarı geri yükle|Düzen|Satır kaydırma|Dar oynatıcıda plak düğmelerin üstünde, genişte soldadır.|Genişlik satır uzunluğunu, yükseklik yazı boyutunu ve aralığı ayarlar.|Yükseklik|Genişlik|Örnek göster|Taşı|Sabitle|Boyut|Şarkı sözü seç…|LRCLIB ile ara|Satıra göre eşitle|1 sn önce|1 sn sonra|Sözleri yenile|Verse’den çık|Söz yok|Bu parça|Oto|kayma yok|Hangi satır başladı|Duraklatıldı|Aranıyor…|Sözler bulunamadı|Çalan yok|Zamanlar|Yaklaşık|Vokal aranıyor|Vokale göre|Dosya|Önbellek|Ağ hatası|Satır yok".Split('|'),
        "Zegar|Odtwarzacz|Tekst piosenki|Ustawienia|Widżety|Autozapis|Zapisano|Błąd zapisu|Przeciągnij widżet na podglądzie, aby go przesunąć|Widoczny|Ukryty|Resetuj rozmiar|Wybierz kolor|Kolor zegara|Język|Wykrywanie wokalu|Wł.|Wył.|Lokalna analiza dźwięku na początku utworu. Bez mikrofonu i nagrywania.|Przywróć automatyczne ustawienia|Układ|Zawijanie wierszy|W wąskim odtwarzaczu płyta jest nad przyciskami, w szerokim po lewej.|Szerokość ustala długość wierszy, wysokość rozmiar liter i odstępy.|Wysokość|Szerokość|Pokaż przykład|Przesuń|Przypnij|Rozmiar|Wybierz tekst…|Szukaj w LRCLIB|Synchronizuj według wiersza|1 s wcześniej|1 s później|Odśwież tekst|Zamknij Verse|Brak tekstu|Ten utwór|Auto|bez przesunięcia|Który wiersz zaczął się w|Pauza|Szukanie tekstu…|Nie znaleziono tekstu|Nic nie gra|Znaczniki czasu|W przybliżeniu|Wykrywanie wokalu|Według wokalu|Plik|Pamięć|Błąd sieci|Brak wierszy".Split('|'),
        "時計|プレーヤー|歌詞|設定|ウィジェット|自動保存|保存しました|保存失敗|プレビューでウィジェットをドラッグして移動|表示|非表示|サイズを戻す|色を選択|時計の色|言語|歌声検出|オン|オフ|曲の冒頭でPCの音声を端末内で解析します。マイク使用や録音はありません。|自動調整に戻す|レイアウト|折り返し|幅が狭いとレコードはボタンの上、広いと左に表示されます。|幅で行の長さ、高さで文字サイズと間隔を調整します。|高さ|幅|例を表示|移動|固定|サイズ|歌詞を選択…|LRCLIBで検索|行で同期|1秒早める|1秒遅らせる|歌詞を更新|Verseを終了|歌詞なし|この曲|自動|ずれなし|開始した行を選択|一時停止|歌詞を検索中…|歌詞が見つかりません|再生なし|タイムコード|推定|歌声を検出中|歌声に同期|ファイル|キャッシュ|通信エラー|行なし".Split('|'),
        "시계|플레이어|가사|설정|위젯|자동 저장|저장됨|저장 실패|미리 보기에서 위젯을 끌어 이동하세요|표시|숨김|크기 초기화|색상 선택|시계 색상|언어|보컬 감지|켜짐|꺼짐|곡 시작 시 PC에서 소리를 분석합니다. 마이크 사용 및 녹음 없음.|자동 조정 복원|배치|줄 바꿈|폭이 좁으면 음반이 버튼 위에, 넓으면 왼쪽에 표시됩니다.|너비는 줄 길이를, 높이는 글자 크기와 간격을 조절합니다.|높이|너비|예시 표시|이동|고정|크기|가사 선택…|LRCLIB 검색|줄 단위 동기화|1초 앞당기기|1초 늦추기|가사 새로 고침|Verse 종료|가사 없음|이 곡|자동|조정 없음|시작한 줄 선택|일시 정지|가사 검색 중…|가사를 찾지 못함|재생 중 아님|시간 정보|추정|보컬 감지 중|보컬에 맞춤|파일|캐시|네트워크 오류|줄 없음".Split('|'),
        "时钟|播放器|歌词|设置|小组件|自动保存|已保存|保存失败|拖动预览中的小组件来调整位置|显示|隐藏|恢复大小|选择颜色|时钟颜色|语言|人声检测|开|关|仅在歌曲开头在本机分析电脑声音。不使用麦克风，也不录音。|恢复自动调整|布局|自动换行|播放器较窄时唱片在按钮上方，较宽时在左侧。|宽度控制行长，高度调整字号和行距。|高度|宽度|显示示例|移动|固定|大小|选择歌词…|在 LRCLIB 搜索|按行同步|提前 1 秒|延后 1 秒|刷新歌词|退出 Verse|无歌词|本曲|自动|无偏移|请选择开始的歌词行|已暂停|搜索歌词中…|未找到歌词|未在播放|时间戳|估算|检测人声中|已按人声同步|文件|缓存|网络错误|无行".Split('|'),
    };
    public static string Clock {get{return labels[Language][0];}}
    public static string Player {get{return labels[Language][1];}}
    public static string Lyrics {get{return labels[Language][2];}}
    public static string Settings {get{return labels[Language][3];}}
    public static string Widgets {get{return labels[Language][4];}}
    public static string AutoSave {get{return labels[Language][5];}}
    public static string Saved {get{return labels[Language][6];}}
    public static string SaveError {get{return labels[Language][7];}}
    public static string Drag {get{return labels[Language][8];}}
    public static string Visible {get{return labels[Language][9];}}
    public static string Hidden {get{return labels[Language][10];}}
    public static string Reset {get{return labels[Language][11];}}
    public static string Choose {get{return labels[Language][12];}}
    public static string Color {get{return labels[Language][13];}}
    public static string LanguageLabel {get{return labels[Language][14];}}
    public static string Voice {get{return labels[Language][15];}}
    public static string On {get{return labels[Language][16];}}
    public static string Off {get{return labels[Language][17];}}
    public static string Audio {get{return labels[Language][18];}}
    public static string Undo {get{return labels[Language][19];}}
    public static string Layout {get{return labels[Language][20];}}
    public static string Wrap {get{return labels[Language][21];}}
    public static string Record {get{return labels[Language][22];}}
    public static string Lines {get{return labels[Language][23];}}
    public static string Height {get{return labels[Language][24];}}
    public static string Width {get{return labels[Language][25];}}
    public static string Example {get{return labels[Language][26];}}
    public static string Move {get{return labels[Language][27];}}
    public static string Lock {get{return labels[Language][28];}}
    public static string Size {get{return labels[Language][29];}}
    public static string Browse {get{return labels[Language][30];}}
    public static string Search {get{return labels[Language][31];}}
    public static string Sync {get{return labels[Language][32];}}
    public static string Earlier {get{return labels[Language][33];}}
    public static string Later {get{return labels[Language][34];}}
    public static string Refresh {get{return labels[Language][35];}}
    public static string Exit {get{return labels[Language][36];}}
    public static string Idle {get{return labels[Language][37];}}
    public static string Track {get{return labels[Language][38];}}
    public static string Auto {get{return labels[Language][39];}}
    public static string Zero {get{return labels[Language][40];}}
    public static string Which {get{return labels[Language][41];}}
    public static string Pause {get{return labels[Language][42];}}
    public static string Finding {get{return labels[Language][43];}}
    public static string Missing {get{return labels[Language][44];}}
    public static string Stopped {get{return labels[Language][45];}}
    public static string Times {get{return labels[Language][46];}}
    public static string Estimate {get{return labels[Language][47];}}
    public static string Detect {get{return labels[Language][48];}}
    public static string Matched {get{return labels[Language][49];}}
    public static string File {get{return labels[Language][50];}}
    public static string Cache {get{return labels[Language][51];}}
    public static string Network {get{return labels[Language][52];}}
    public static string Empty {get{return labels[Language][53];}}
    public static string TranslateStatus(string text){
        return text.Replace("Нет воспроизведения",Stopped).Replace("Нет подходящего трека",Stopped)
            .Replace("Поиск текста…",Finding).Replace("Пауза",Pause).Replace("Текст не найден",Missing)
            .Replace("Ошибка сети · повторю поиск",Network).Replace("Нет строк",Empty)
            .Replace("Таймкоды",Times).Replace("Приблизительно",Estimate).Replace("Ищу начало вокала",Detect)
            .Replace("Подстроено по вокалу",Matched).Replace("Кэш",Cache).Replace("Файл",File);
    }
}
