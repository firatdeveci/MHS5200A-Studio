using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using System.Windows.Threading;
namespace MHS5200A.Studio;
public sealed class WaveEditorPanel
{
    public Grid Content{get;}=new(){Margin=new Thickness(0,8,0,0)};
    internal WaveDocument Document{get;}=new();
    readonly DeviceClient client;readonly Func<Func<Task>,Task> run;readonly Action<DeviceState> show;readonly Action<string> notify;
    readonly ComboBox slot=new(){ItemsSource=Enumerable.Range(0,16).Select(i=>$"Arb {i:00}").ToArray(),SelectedIndex=1,Width=100},target=new(){ItemsSource=new[]{"CH1","CH2"},SelectedIndex=0,Width=90};
    readonly TextBox gain=new(){Text="1"},offset=new(){Text="0"},phase=new(){Text="90"};
    readonly TextBlock details=Ui.Text("",12,"#A8B9CE"),location=Ui.Text("Grafikte sol tuşla çizim yapın.",12,"#A8B9CE"),transfer=Ui.Text("Cihaza Yaz yalnızca seçilen Arb yuvasını değiştirir.",12,"#95AAC5");
    readonly ProgressBar progress=new(){Height=5,Maximum=100,Visibility=Visibility.Collapsed,Foreground=Ui.Brush("#3DD6C6"),Background=Ui.Brush("#26374D")};
    readonly List<Control> connectionControls=[];readonly StackPanel tools=new();readonly WrapPanel toolbar=new();
    readonly EditorCanvas canvas;readonly Button undo,redo,read,write,activate;
    readonly WaveOperandPanel signalA,signalB;readonly WrapPanel mathBar=new();
    readonly ComboBox mathOperation=new(){ItemsSource=new[]{"A + B","A − B","A × B","A ÷ B","Ortalama","Minimum","Maksimum"},SelectedIndex=2,Width=105};
    readonly CheckBox normalizeMath=new(){Content="Taşanı Normalize Et",IsChecked=true,FontSize=11,Margin=new Thickness(8,0,8,0)};
    readonly CheckBox liveMath=new(){Content="Canlı",IsChecked=true,FontSize=11,Margin=new Thickness(0,0,8,0)};
    readonly DispatcherTimer liveTimer=new(){Interval=TimeSpan.FromMilliseconds(30)};
    long lastLiveStamp;bool stopped;
    readonly CheckBox samePolarity=new(){Content="Çizimle Aynı Polarite",IsChecked=true,FontSize=11,Margin=new Thickness(0,0,10,0)};
    bool connected,busy,dirty;int? writtenSlot;
    public WaveEditorPanel(DeviceClient client,Func<Func<Task>,Task> run,Action<DeviceState> show,Action<string> notify)
    {
        this.client=client;this.run=run;this.show=show;this.notify=notify;
        Content.RowDefinitions.Add(new(){Height=GridLength.Auto});Content.RowDefinitions.Add(new());Content.RowDefinitions.Add(new(){Height=GridLength.Auto});
        toolbar.Margin=new Thickness(0,0,0,10);toolbar.Children.Add(Ui.Button("Dosya Aç",Open));toolbar.Children.Add(Ui.Button("Dosya Kaydet",Save));undo=Ui.Button("↶ Geri Al",()=>Edit(Document.Undo));redo=Ui.Button("↷ İleri Al",()=>Edit(Document.Redo));toolbar.Children.Add(undo);toolbar.Children.Add(redo);toolbar.Children.Add(Ui.Text("  Bellek Yuvası  ",12,"#95AAC5"));toolbar.Children.Add(slot);slot.Margin=new Thickness(0,0,8,0);
        read=Ui.Button("Cihazdan Oku",Read);write=Ui.Button("Cihaza Yaz",Write);toolbar.Children.Add(read);toolbar.Children.Add(write);connectionControls.AddRange([read,write]);Content.Children.Add(toolbar);
        var body=new Grid();body.ColumnDefinitions.Add(new(){Width=new GridLength(.38,GridUnitType.Star),MinWidth=210,MaxWidth=370});body.ColumnDefinitions.Add(new(){Width=new GridLength(12)});body.ColumnDefinitions.Add(new());body.ColumnDefinitions.Add(new(){Width=new GridLength(12)});body.ColumnDefinitions.Add(new(){Width=new GridLength(225)});Grid.SetRow(body,1);Content.Children.Add(body);
        signalA=new WaveOperandPanel("Sinyal A","#3DD6C6",0,()=>Document.Values);signalB=new WaveOperandPanel("Sinyal B","#B09BFF",5,()=>Document.Values);
        var sources=new Grid();sources.RowDefinitions.Add(new());sources.RowDefinitions.Add(new(){Height=new GridLength(10)});sources.RowDefinitions.Add(new());
        sources.Children.Add(new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=signalA.Content});var sourceB=new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=signalB.Content};Grid.SetRow(sourceB,2);sources.Children.Add(sourceB);body.Children.Add(sources);
        var plot=new Grid();plot.RowDefinitions.Add(new(){Height=GridLength.Auto});plot.RowDefinitions.Add(new(){Height=GridLength.Auto});plot.RowDefinitions.Add(new());plot.RowDefinitions.Add(new(){Height=GridLength.Auto});var heading=new StackPanel{Margin=new Thickness(16,12,16,0)};heading.Children.Add(Ui.Text("DALGA EDİTÖRÜ",11,"#3DD6C6"));heading.Children.Add(Ui.Text("Sonuç / Serbest Çizim",19));plot.Children.Add(heading);
        mathBar.Margin=new Thickness(16,10,12,4);mathBar.Children.Add(mathOperation);mathBar.Children.Add(normalizeMath);mathBar.Children.Add(liveMath);liveMath.ToolTip="A/B parametreleri değişince sonucu otomatik hesaplar. Serbest çizim, dönüşüm, dosya/cihaz okuması ve geri almada kapanır.";var combine=Ui.Button("Sonucu Oluştur",CombineSignals);combine.Padding=new Thickness(8,6,8,6);combine.Margin=new Thickness(0);mathBar.Children.Add(combine);mathOperation.ToolTip="İki hazırlanan sinyal üzerinde örnek bazında işlem yapar. Bölmede sıfır paydalı örnekler 0 olur.";normalizeMath.ToolTip="Sonuç ±1 aralığını aşarsa biçimi koruyarak ölçekler. Kapalıysa taşan örnekler ±1'de kesilir.";Grid.SetRow(mathBar,1);plot.Children.Add(mathBar);
        canvas=new EditorCanvas(Document){Margin=new Thickness(8,4,8,0)};canvas.CursorChanged+=text=>location.Text=text;canvas.StrokeStarted+=PauseLive;canvas.StrokeCompleted+=()=>MarkChanged();Grid.SetRow(canvas,2);plot.Children.Add(canvas);details.Margin=new Thickness(16,6,16,14);Grid.SetRow(details,3);plot.Children.Add(details);var resultBorder=new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=plot};Grid.SetColumn(resultBorder,2);body.Children.Add(resultBorder);
        tools.Margin=new Thickness(14);var side=new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=tools};Grid.SetColumn(side,4);body.Children.Add(side);
        tools.Children.Add(Ui.Text("Düzenleme",15));
        var transform=new Grid{Margin=new Thickness(0,12,0,0)};transform.ColumnDefinitions.Add(new());transform.ColumnDefinitions.Add(new());Field(transform,"Çarpan",gain,0);Field(transform,"Offset · Normalize",offset,1);tools.Children.Add(transform);ToolButton(tools,Ui.Button("Genlik / Offset Uygula",()=>Edit(()=>Document.Transform(Number(gain),Number(offset)))));
        Separator(tools);
        var phaseRow=new DockPanel{Margin=new Thickness(0,0,0,0)};phase.Width=65;DockPanel.SetDock(phase,Dock.Right);phaseRow.Children.Add(phase);phaseRow.Children.Add(Ui.Text("Faz Kaydır · °",12,"#A8B9CE"));tools.Children.Add(phaseRow);ToolButton(tools,Ui.Button("Fazı Kaydır",()=>Edit(()=>Document.Rotate(Number(phase)))));
        Separator(tools);
        var mirror=new Grid();mirror.ColumnDefinitions.Add(new());mirror.ColumnDefinitions.Add(new());var mirrorButton=Ui.Button("Aynala",()=>Edit(Document.Mirror));var invertButton=Ui.Button("Tersle",()=>Edit(Document.Invert));mirrorButton.Height=invertButton.Height=32;mirrorButton.Margin=new Thickness(0,0,4,0);invertButton.Margin=new Thickness(4,0,0,0);Grid.SetColumn(invertButton,1);mirror.Children.Add(mirrorButton);mirror.Children.Add(invertButton);tools.Children.Add(mirror);ToolButton(tools,Ui.Button("Normalize Et",()=>Edit(Document.Normalize)));
        var channelRow=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,7)};samePolarity.ToolTip="Yuvayı seçerken hedef kanaldaki Tersle ayarını kapatır. Kapalıysa cihazdaki Tersle ayarı korunur ve çıkış çizime göre ters olabilir.";channelRow.Children.Add(samePolarity);channelRow.Children.Add(Ui.Text("Kanal  ",12,"#A8B9CE"));channelRow.Children.Add(target);activate=Ui.Button("Yazılan Yuvayı Seç",Activate);activate.ToolTip="Doğrulanarak yazılan Arb yuvasını seçili kanalın dalga türü yapar. Çıkış anahtarını değiştirmez.";channelRow.Children.Add(activate);channelRow.Margin=new Thickness(12,0,0,0);connectionControls.Add(activate);
        var footer=new Grid{Margin=new Thickness(0,10,0,0)};footer.RowDefinitions.Add(new(){Height=GridLength.Auto});footer.RowDefinitions.Add(new(){Height=GridLength.Auto});footer.RowDefinitions.Add(new(){Height=GridLength.Auto});var footerLine=new DockPanel();DockPanel.SetDock(channelRow,Dock.Right);footerLine.Children.Add(channelRow);location.TextTrimming=TextTrimming.CharacterEllipsis;footerLine.Children.Add(location);footer.Children.Add(footerLine);transfer.TextWrapping=TextWrapping.Wrap;transfer.Margin=new Thickness(0,5,0,5);Grid.SetRow(transfer,1);footer.Children.Add(transfer);Grid.SetRow(progress,2);footer.Children.Add(progress);Grid.SetRow(footer,2);Content.Children.Add(footer);
        foreach(var input in new[]{gain,offset,phase})input.PreviewMouseWheel+=(_,e)=>{e.Handled=true;DigitWheel.Adjust(input,e.Delta,input==phase?0:input==gain?-10:-2,input==phase?360:input==gain?10:2,4,input==phase);};
        Document.Changed+=()=>{canvas.InvalidateVisual();dirty=true;writtenSlot=null;UpdateDetails();Enable();};Document.Generate(0);Calculate(true);Document.ClearHistory();dirty=false;lastLiveStamp=0;UpdateDetails();SetConnected(false);
        signalA.Changed+=ScheduleLive;signalB.Changed+=ScheduleLive;mathOperation.SelectionChanged+=(_,_)=>ScheduleLive();normalizeMath.Checked+=(_,_)=>ScheduleLive();normalizeMath.Unchecked+=(_,_)=>ScheduleLive();liveMath.Checked+=(_,_)=>ScheduleLive();liveMath.Unchecked+=(_,_)=>liveTimer.Stop();liveTimer.Tick+=(_,_)=>{liveTimer.Stop();Calculate(true);};
    }
    static void ToolButton(Panel parent,Button button){button.Height=32;button.Margin=new Thickness(0,8,0,0);parent.Children.Add(button);}
    static void Separator(Panel parent)=>parent.Children.Add(new Border{Height=1,Background=Ui.Brush("#2B3A50"),Margin=new Thickness(0,14,0,14)});
    void ScheduleLive(){if(stopped||busy||liveMath.IsChecked!=true)return;liveTimer.Stop();liveTimer.Start();}
    void PauseLive(){liveTimer.Stop();liveMath.IsChecked=false;lastLiveStamp=0;}
    void FlushLive(){if(liveTimer.IsEnabled){liveTimer.Stop();Calculate(true);}}
    public void Stop(){stopped=true;liveTimer.Stop();}
    void CombineSignals(){liveTimer.Stop();Calculate(false);}
    void Calculate(bool automatic)
    {
        if(stopped||busy)return;
        try{if(!signalA.IsValid||!signalB.IsValid){if(automatic){transfer.Text="Canlı sonuç bekliyor · Sinyal A/B parametrelerini tamamlayın.";return;}throw new ArgumentException("Sinyal A ve B parametrelerini kontrol edin.");}
            var result=WaveMath.Combine(signalA.Samples,signalB.Samples,mathOperation.SelectedIndex,normalizeMath.IsChecked==true);
            if(!Document.Values.SequenceEqual(result.Samples)){long now=Environment.TickCount64;Document.Replace(result.Samples,!automatic||now-lastLiveStamp>500);lastLiveStamp=automatic?now:0;}
            transfer.Text=$"{(automatic?"Canlı · ":"")}{mathOperation.SelectedItem} · 2048 örnek"+(result.Scaled?" · Tepe normalize edildi":result.Clipped>0?$" · {result.Clipped} örnek kesildi":"")+(result.ZeroDivisors>0?$" · {result.ZeroDivisors} sıfıra bölme örneği 0 yapıldı":"")+" · Cihaza yazılmadı.";
        }catch(Exception ex){transfer.Text=ex.Message;if(!automatic)notify(ex.Message);}
    }
    static void Field(Grid grid,string label,TextBox input,int col){var panel=new StackPanel{Margin=new Thickness(0,0,col==0?8:0,0)};panel.Children.Add(Ui.Text(label,10,"#95AAC5"));input.Margin=new Thickness(0,4,0,0);panel.Children.Add(input);Grid.SetColumn(panel,col);grid.Children.Add(panel);}
    static double Number(TextBox t){if(!double.TryParse(t.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double value)||!double.IsFinite(value))throw new ArgumentException("Geçerli bir sayı girin.");return value;}
    void MarkChanged(){dirty=true;writtenSlot=null;UpdateDetails();Enable();}
    void UpdateDetails(){var data=Document.Values;details.Text=$"Min {data.Min():0.###}  ·  Maks {data.Max():0.###}  ·  12 bit / 0–4095";}
    void Edit(Action edit){PauseLive();try{edit();transfer.Text="Düzenlendi · Henüz cihaz belleğine yazılmadı.";}catch(Exception ex){notify(ex.Message);transfer.Text=ex.Message;}}
    bool Discard()=>!dirty||Localization.Show("Kaydedilmemiş düzenlemeler değiştirilecek. Devam edilsin mi?","Dalga Editörü",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
    void Open(){var dialog=new OpenFileDialog{Title=Localization.T("Dalga Dosyası Aç"),Filter=Localization.T("Dalga Dosyası|*.mhswave;*.json;*.csv;*.txt|Tüm Dosyalar|*.*")};if(dialog.ShowDialog()!=true)return;try{var raw=WaveDocument.ParseFile(File.ReadAllText(dialog.FileName));if(!Discard())return;PauseLive();Document.LoadRaw(raw);dirty=false;transfer.Text=Path.GetFileName(dialog.FileName)+" açıldı · Cihaza yazılmadı.";}catch(Exception ex){notify("Dosya açılamadı: "+ex.Message);}}
    void Save(){FlushLive();var dialog=new SaveFileDialog{Title=Localization.T("Dalga Dosyası Kaydet"),FileName="Dalga.mhswave",Filter=Localization.T("Dalga Dosyası|*.mhswave|CSV Örnekleri|*.csv"),AddExtension=true};if(dialog.ShowDialog()!=true)return;try{File.WriteAllText(dialog.FileName,dialog.FilterIndex==2?Document.ToCsv():Document.ToJson());dirty=false;transfer.Text=Path.GetFileName(dialog.FileName)+" kaydedildi.";}catch(Exception ex){notify("Dosya kaydedilemedi: "+ex.Message);}}
    async Task Operation(Func<Task> action){if(busy||!connected)return;busy=true;liveTimer.Stop();progress.Value=0;progress.Visibility=Visibility.Visible;Enable();try{await run(async()=>{try{await action();}catch(Exception ex){transfer.Text=ex.Message;throw;}});}finally{busy=false;progress.Visibility=Visibility.Collapsed;progress.IsIndeterminate=false;Enable();}}
    async Task Read(){if(!Discard())return;int index=slot.SelectedIndex;progress.IsIndeterminate=true;await Operation(async()=>{transfer.Text=$"Arb {index:00} cihazdan okunuyor…";var waveform=await client.ReadArbitraryAsync(index,true);if(waveform.HasErasedSamples){transfer.Text=$"Arb {index:00} boş veya kısmen boş. Mevcut çizim korunuyor.";notify(transfer.Text);return;}PauseLive();Document.LoadRaw(waveform.Samples);dirty=false;writtenSlot=index;transfer.Text=$"Arb {index:00} · 2048 örnek cihazdan okundu.";notify(transfer.Text);});}
    async Task Write(){FlushLive();if(liveMath.IsChecked==true&&(!signalA.IsValid||!signalB.IsValid)){notify("Önce A/B girişlerini düzeltin.");return;}int index=slot.SelectedIndex;if(Localization.Show($"Arb {index:00} yuvasındaki kayıt bu çizimle değiştirilecek.\n2048 örnek yazılacak ve geri okunarak doğrulanacak.\nDevam edilsin mi?","Cihaza Dalga Yaz",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;var data=Document.Raw();await Operation(async()=>{transfer.Text=$"Arb {index:00} yazılıyor ve doğrulanıyor…";var reporter=new Progress<int>(value=>{progress.Value=value;transfer.Text=$"Arb {index:00} · {(value<50?"Yazılıyor":"Doğrulanıyor")} · %{value}";});await client.WriteArbitraryAsync(index,data,reporter);writtenSlot=index;dirty=false;transfer.Text=$"Arb {index:00} · 2048 örnek yazıldı, tamamı geri okunarak doğrulandı.";notify(transfer.Text);});}
    async Task Activate(){FlushLive();if(writtenSlot is not int index)return;int ch=target.SelectedIndex+1;await Operation(async()=>{var actual=await client.SelectArbitraryAsync(ch,index,samePolarity.IsChecked==true);show(actual);transfer.Text=$"CH{ch}: Arb {index:00} seçildi · "+(actual.Channels[ch-1].Inverted==true?"Tersle açık; çıkış çizime göre ters.":"Çizim polaritesiyle aynı.")+" Çıkış anahtarı korundu.";notify(transfer.Text);});}
    internal void TestSourceWheel(bool first,string field,int delta)=>(first?signalA:signalB).TestWheel(field,delta);
    internal void TestLive(bool value){liveMath.IsChecked=value;}
    internal void TestCombine(int operation){mathOperation.SelectedIndex=operation;CombineSignals();}
    internal Task ActivateForTest()=>Activate();
    internal async Task ReadSlotForTest(int index){slot.SelectedIndex=index;await Read();}
    public void SetConnected(bool value){connected=value;Enable();}
    void Enable(){activate.Content=writtenSlot is int index?$"Arb {index:00} Yuvayı Seç":"Yazılan Yuvayı Seç";foreach(var c in connectionControls)c.IsEnabled=connected&&!busy;activate.IsEnabled=connected&&!busy&&writtenSlot.HasValue;slot.IsEnabled=!busy;target.IsEnabled=!busy;samePolarity.IsEnabled=!busy;if(busy)liveTimer.Stop();tools.IsEnabled=!busy;signalA.Content.IsEnabled=!busy;signalB.Content.IsEnabled=!busy;mathBar.IsEnabled=!busy;canvas.IsEnabled=!busy;toolbar.IsEnabled=!busy;undo.IsEnabled=!busy&&Document.CanUndo;redo.IsEnabled=!busy&&Document.CanRedo;}
}
public sealed class EditorCanvas:FrameworkElement
{
    readonly WaveDocument doc;bool drawing;int last;double lastValue;
    public event Action<string>? CursorChanged;public event Action? StrokeCompleted;public event Action? StrokeStarted;
    public EditorCanvas(WaveDocument document){doc=document;Cursor=Cursors.Cross;Focusable=true;ClipToBounds=true;}
    Rect Plot=>new(56,30,Math.Max(1,ActualWidth-78),Math.Max(1,ActualHeight-68));
    (int Index,double Value) Coordinates(Point p){var r=Plot;return(Math.Clamp((int)Math.Round((p.X-r.Left)/r.Width*2047),0,2047),Math.Clamp(1-(p.Y-r.Top)/r.Height*2,-1,1));}
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){if(!IsEnabled||!Plot.Contains(e.GetPosition(this)))return;Focus();StrokeStarted?.Invoke();doc.Begin();drawing=true;CaptureMouse();(last,lastValue)=Coordinates(e.GetPosition(this));doc.Stroke(last,lastValue,last,lastValue);e.Handled=true;}
    protected override void OnMouseMove(MouseEventArgs e){var (index,value)=Coordinates(e.GetPosition(this));CursorChanged?.Invoke($"Örnek {index}  ·  Normalize {value:0.000}  ·  Ham {WaveDocument.Encode(value)}");if(!drawing)return;doc.Stroke(last,lastValue,index,value);last=index;lastValue=value;}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){if(!drawing)return;drawing=false;ReleaseMouseCapture();StrokeCompleted?.Invoke();e.Handled=true;}
    protected override void OnLostMouseCapture(MouseEventArgs e){if(drawing){drawing=false;StrokeCompleted?.Invoke();}base.OnLostMouseCapture(e);}
    protected override void OnRender(DrawingContext dc){if(ActualWidth<100||ActualHeight<100)return;var r=Plot;dc.DrawRectangle(Ui.Brush("#09121E"),null,new Rect(0,0,ActualWidth,ActualHeight));
        void Text(string value,double x,double y)=>dc.DrawText(new FormattedText(Localization.T(value),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),12,Ui.Brush("#A8B9CE"),VisualTreeHelper.GetDpi(this).PixelsPerDip),new(x,y));
        var pen=new Pen(Ui.Brush("#24354A"),1);for(int i=0;i<=8;i++){double x=r.Left+r.Width*i/8;dc.DrawLine(pen,new(x,r.Top),new(x,r.Bottom));}for(int i=0;i<=4;i++){double y=r.Top+r.Height*i/4;dc.DrawLine(pen,new(r.Left,y),new(r.Right,y));Text((1-i*.5).ToString("0.0"),12,y-8);}dc.DrawLine(new Pen(Ui.Brush("#526985"),1),new(r.Left,r.Top+r.Height/2),new(r.Right,r.Top+r.Height/2));Text("Normalize",10,4);for(int i=0;i<=4;i++){int index=(int)Math.Round(2047*i/4d);Text(index.ToString(),r.Left+r.Width*i/4-14,r.Bottom+7);}Text("Örnek",r.Left+r.Width/2-18,r.Bottom+24);
        var geometry=new StreamGeometry();using(var c=geometry.Open())for(int i=0;i<2048;i++){var point=new Point(r.Left+r.Width*i/2047,r.Top+(1-doc.Values[i])*r.Height/2);if(i==0)c.BeginFigure(point,false,false);else c.LineTo(point,true,false);}dc.DrawGeometry(null,new Pen(Ui.Brush("#B09BFF"),2),geometry);
    }
}













