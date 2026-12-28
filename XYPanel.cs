using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace MHS5200A.Studio;
public sealed class XYPanel
{
    public Grid Content{get;}=new(){Margin=new Thickness(0,8,0,0)};
    readonly XYSourcePanel source;
    readonly DeviceClient client;readonly Func<Func<Task>,Task> run;readonly Action<DeviceState> show;readonly Action<string> notify;
    readonly ComboBox shapes=new(){ItemsSource=XYShapes.Names,SelectedIndex=0},slotX=new(){ItemsSource=Enumerable.Range(0,16).Select(i=>$"Arb {i:00}").ToArray(),SelectedIndex=0},slotY=new(){ItemsSource=Enumerable.Range(0,16).Select(i=>$"Arb {i:00}").ToArray(),SelectedIndex=1};
    readonly TextBox rotation=new(){Text="0"},size=new(){Text="90"},frequency=new(){Text="100"},amplitude=new(){Text="4"};
    readonly CheckBox mirrorX=new(){Content="X Aynala",Margin=new Thickness(0)},mirrorY=new(){Content="Y Aynala",Margin=new Thickness(8,0,0,0)};
    readonly TextBlock info=Ui.Text("",12,"#A8B9CE"),status=Ui.Text("Şekli seçin; yazmadan önce XY önizlemesini kontrol edin.",12,"#95AAC5");
    readonly ProgressBar progress=new(){Height=5,Maximum=100,Visibility=Visibility.Collapsed,Foreground=Ui.Brush("#3DD6C6"),Background=Ui.Brush("#26374D")};
    readonly XYCanvas preview=new();readonly WaveThumbnail xPreview=new(){Color=Ui.Brush("#3DD6C6")},yPreview=new(){Color=Ui.Brush("#B09BFF")};readonly StackPanel controls=new();readonly Button prepare,settings;
    readonly Button outputButton;bool? outputState;bool outputSending;bool? paintedOutput;bool outputColorInitialized;
    XYDrawing? drawing;bool busy,connected,ready;
    public XYPanel(DeviceClient client,Func<Func<Task>,Task> run,Action<DeviceState> show,Action<string> notify)
    {
        this.client=client;this.run=run;this.show=show;this.notify=notify;source=new XYSourcePanel(shapes);
        Content.RowDefinitions.Add(new());Content.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var body=new Grid();body.ColumnDefinitions.Add(new());body.ColumnDefinitions.Add(new(){Width=new GridLength(12)});body.ColumnDefinitions.Add(new(){Width=new GridLength(275)});Content.Children.Add(body);
        var graph=new Grid();graph.RowDefinitions.Add(new(){Height=GridLength.Auto});graph.RowDefinitions.Add(new());graph.RowDefinitions.Add(new(){Height=new GridLength(75)});var header=new StackPanel{Margin=new Thickness(16,12,16,8)};header.Children.Add(Ui.Text("CH1 → X   ·   CH2 → Y",11,"#3DD6C6"));header.Children.Add(Ui.Text("XY Şekil Önizlemesi",22));header.Children.Add(source.Content);graph.Children.Add(header);preview.Margin=new Thickness(12,0,12,8);Grid.SetRow(preview,1);graph.Children.Add(preview);
        var waves=new Grid{Margin=new Thickness(16,0,16,12)};waves.ColumnDefinitions.Add(new());waves.ColumnDefinitions.Add(new(){Width=new GridLength(12)});waves.ColumnDefinitions.Add(new());waves.Children.Add(Mini("X(t) · Arb → CH1",xPreview,"#3DD6C6"));var yp=Mini("Y(t) · Arb → CH2",yPreview,"#B09BFF");Grid.SetColumn(yp,2);waves.Children.Add(yp);Grid.SetRow(waves,2);graph.Children.Add(waves);body.Children.Add(new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=graph});
        controls.Margin=new Thickness(12);var side=new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(9),Child=controls};Grid.SetColumn(side,2);body.Children.Add(side);
        controls.Children.Add(Ui.Text("Çizim Kaynağı",14));source.Mode.Margin=new Thickness(0,4,0,7);controls.Children.Add(source.Mode);
        var geometry=new Grid{Margin=new Thickness(0,0,0,8)};geometry.ColumnDefinitions.Add(new());geometry.ColumnDefinitions.Add(new());Field(geometry,"Dönüş · °",rotation,0);Field(geometry,"Boyut · %",size,1);controls.Children.Add(geometry);
        var mirrors=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,8)};mirrors.Children.Add(mirrorX);mirrors.Children.Add(mirrorY);controls.Children.Add(mirrors);
        var slots=new Grid{Margin=new Thickness(0,0,0,7)};slots.ColumnDefinitions.Add(new());slots.ColumnDefinitions.Add(new());Field(slots,"CH1 · X Yuvası",slotX,0);Field(slots,"CH2 · Y Yuvası",slotY,1);controls.Children.Add(slots);
        Add("Çizim Tekrarı · Hz",frequency);Add("Genlik · Vpp",amplitude);
        prepare=Ui.Button("Çifti Yaz ve XY Hazırla",Prepare);prepare.Height=38;prepare.Margin=new Thickness(0,6,0,0);prepare.Background=Ui.Brush("#237E70");controls.Children.Add(prepare);settings=Ui.Button("Yalnızca Hız / Genlik Uygula",ApplySettings);settings.Height=34;settings.Margin=new Thickness(0,6,0,0);controls.Children.Add(settings);
        outputButton=Ui.Button("Çıkışı Aktif Et",ToggleOutput);outputButton.Height=34;outputButton.Margin=new Thickness(0,6,0,0);outputButton.ToolTip="Sinyal Kontrolü sekmesindeki Çıkış anahtarıyla aynı çıkışı kontrol eder.";controls.Children.Add(outputButton);
        var outputNote=Ui.Text("Yüklerken çıkış kapatılır; doğrulama bitince açılır.",11,"#A8B9CE");outputNote.TextWrapping=TextWrapping.Wrap;outputNote.LineHeight=17;outputNote.Margin=new Thickness(0,10,0,0);controls.Children.Add(outputNote);
        var footer=new StackPanel{Margin=new Thickness(0,10,0,0)};info.Text="Skop: XY · X=CH1 / Y=CH2 · DC kuplaj · Aynı V/div ve prob oranı · Skopta Invert kapalı";info.TextWrapping=TextWrapping.Wrap;info.LineHeight=18;footer.Children.Add(info);status.TextWrapping=TextWrapping.Wrap;status.LineHeight=18;status.Margin=new Thickness(0,5,0,5);footer.Children.Add(status);footer.Children.Add(progress);Grid.SetRow(footer,1);Content.Children.Add(footer);
        preview.StrokeCompleted+=points=>source.AddStroke(points);source.Changed+=RefreshShape;Content.AllowDrop=true;Content.DragOver+=(_,e)=>{e.Effects=!busy&&!source.Working&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};Content.Drop+=async(_,e)=>{if(busy||source.Working||e.Data.GetData(DataFormats.FileDrop) is not string[] files||files.Length==0)return;e.Handled=true;await source.LoadImage(files[0]);};
        shapes.SelectionChanged+=(_,_)=>RefreshShape();slotX.SelectionChanged+=(_,_)=>InvalidateReady();slotY.SelectionChanged+=(_,_)=>InvalidateReady();foreach(var c in new[]{mirrorX,mirrorY}){c.Checked+=(_,_)=>RefreshShape();c.Unchecked+=(_,_)=>RefreshShape();}
        rotation.TextChanged+=(_,_)=>RefreshShape();size.TextChanged+=(_,_)=>RefreshShape();amplitude.TextChanged+=(_,_)=>{UpdateVoltage();};
        foreach(var input in new[]{rotation,size,frequency,amplitude})input.PreviewMouseWheel+=(_,e)=>{e.Handled=true;DigitWheel.Adjust(input,e.Delta,input==size?1:input==frequency?.1:0,input==rotation?360:input==size?100:input==frequency?1000:20,2,input==rotation);};AmplitudeInput.Attach(amplitude,()=>20);RefreshShape();SetConnected(false);
    }
    static Grid Mini(string title,WaveThumbnail plot,string color){var grid=new Grid();grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new());grid.Children.Add(Ui.Text(title,11,color));plot.Margin=new Thickness(0,5,0,0);Grid.SetRow(plot,1);grid.Children.Add(plot);return grid;}
    static void Field(Grid grid,string label,Control input,int column){var p=new StackPanel{Margin=new Thickness(column==0?0:8,0,0,0)};p.Children.Add(Ui.Text(label,10,"#95AAC5"));input.Margin=new Thickness(0,4,0,0);input.Height=30;p.Children.Add(input);Grid.SetColumn(p,column);grid.Children.Add(p);}
    void Add(string label,TextBox input){var row=new Grid{Margin=new Thickness(0,0,0,5)};row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=new GridLength(90)});row.Children.Add(Ui.Text(label,12,"#A8B9CE"));Grid.SetColumn(input,1);input.Height=31;row.Children.Add(input);controls.Children.Add(row);}
    static double Number(TextBox input){if(!double.TryParse(input.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double n)||!double.IsFinite(n))throw new ArgumentException("Geçerli sayısal değerleri girin.");return n;}
    void RefreshShape()
    {
        try{if(source.IsCustom){if(source.Paths is null)throw new ArgumentException(source.Message);drawing=((Func<IEnumerable<Point>,double,double,bool,bool,XYDrawing>)(source.IsMouse?XYShapes.FromCanvas:XYShapes.FromPath))(XYCustomPaths.Join(source.Paths),Number(rotation),Number(size)/100,mirrorX.IsChecked==true,mirrorY.IsChecked==true);status.Text=source.Message+" · 2048 X/Y örneği · Henüz cihaza yazılmadı.";}else{drawing=XYShapes.Create(shapes.SelectedIndex,Number(rotation),Number(size)/100,mirrorX.IsChecked==true,mirrorY.IsChecked==true);status.Text="2048 X + 2048 Y örneği hazır · Önizleme; henüz cihaza yazılmadı.";}preview.Drawing=drawing;xPreview.Data=drawing.X;yPreview.Data=drawing.Y;}
        catch(Exception ex){drawing=null;preview.Drawing=null;xPreview.Data=yPreview.Data=null;status.Text=ex.Message;}
        preview.Editable=source.IsMouse&&!busy;preview.InvalidateVisual();xPreview.InvalidateVisual();yPreview.InvalidateVisual();UpdateVoltage();InvalidateReady();
    }
    void UpdateVoltage(){try{preview.Amplitude=Math.Clamp(Number(amplitude),0,20);}catch{preview.Amplitude=0;}preview.InvalidateVisual();}
    void InvalidateReady(){ready=false;Enable();}
    async Task Operation(Func<Task> action){if(busy||!connected)return;busy=true;progress.Value=0;progress.Visibility=Visibility.Visible;Enable();try{await run(async()=>{try{await action();}catch(Exception ex){status.Text=ex.Message;throw;}});}finally{busy=false;progress.Visibility=Visibility.Collapsed;Enable();}}
    async Task Prepare()
    {
        if(drawing is null)return;int x=slotX.SelectedIndex,y=slotY.SelectedIndex;double hz,amp;try{hz=Number(frequency);amp=Number(amplitude);DeviceClient.ValidateXY(x,y,hz,amp);}catch(Exception ex){status.Text=ex.Message;return;}
        if(Localization.Show($"{(source.IsCustom?source.Label:shapes.SelectedItem)} çizimi için Arb {x:00} ve Arb {y:00} kayıtları değiştirilecek.\n\nÇıkış kapatılacak; CH1=X, CH2=Y, iki kanal {hz:0.##} Hz / {amp:0.##} Vpp, offset 0, Tersle kapalı, Takip kapalı ve faz 0° ayarlanacak.\n\nBaşarıyla tamamlanınca çıkış otomatik açılacak.\n\nMevcut bu iki kaydın üzerine yazılsın mı?","XY Çiftini Cihaza Yaz",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        var snapshot=new XYDrawing((double[])drawing.X.Clone(),(double[])drawing.Y.Clone());ready=false;await Operation(async()=>{var report=new Progress<XYProgress>(p=>{progress.Value=p.Percent;status.Text=$"{p.Stage} · %{p.Percent}";});show(await client.PrepareXYAsync(snapshot,x,y,hz,amp,report));ready=true;status.Text=$"XY hazır: Arb {x:00} → CH1 / X, Arb {y:00} → CH2 / Y. Çıkış açık; skopu XY moduna alın.";notify(status.Text);});
    }
    async Task ApplySettings(){if(!ready)return;int x=slotX.SelectedIndex,y=slotY.SelectedIndex;double hz,amp;try{hz=Number(frequency);amp=Number(amplitude);DeviceClient.ValidateXY(x,y,hz,amp);}catch(Exception ex){status.Text=ex.Message;return;}await Operation(async()=>{show(await client.UpdateXYSettingsAsync(x,y,hz,amp));status.Text="XY hız/genlik ve 0° faz doğrulandı. Arb belleğine tekrar yazılmadı.";notify(status.Text);});}
    internal void PreviewShape(int index){source.UsePreset();shapes.SelectedIndex=index;}
    internal void PreviewMouse(){source.UseMouse();source.AddStroke(new[]{new Point(-.7,-.5),new Point(-.7,.5),new Point(0,.1),new Point(.7,.5),new Point(.7,-.5)});}
    internal void PreviewText(string value)=>source.SetText(value);
    internal Task PreviewImage(string path)=>source.LoadImage(path);
    public void Stop()=>source.Stop();
    public void SyncOutput(bool value){outputState=value;Enable();}
    async Task ToggleOutput(){if(busy||outputSending||!connected||outputState is not bool current)return;outputSending=true;Enable();try{await run(async()=>{var actual=await client.SetGlobalAsync(current?":s1b0":":s1b1");show(actual);SyncOutput(actual.Output);notify(actual.Output?"Çıkış açık; cihazdan doğrulandı.":"Çıkış kapalı; cihazdan doğrulandı.");});}finally{outputSending=false;Enable();}}
    internal Task TestToggleOutput()=>ToggleOutput();
    internal bool? TestOutput=>outputState;
    internal bool TestOutputEnabled=>outputButton.IsEnabled;
    public void SetConnected(bool value){if(connected&&!value)ready=false;if(!value)outputState=null;connected=value;Enable();}
    void Enable(){preview.Editable=source.IsMouse&&!busy;controls.IsEnabled=!busy;source.Content.IsEnabled=!busy&&!source.Working;prepare.IsEnabled=connected&&!busy&&!outputSending&&!source.Working&&drawing is not null;settings.IsEnabled=connected&&!busy&&!outputSending&&ready;if(outputButton is not null){outputButton.IsEnabled=connected&&!busy&&!outputSending&&outputState.HasValue;string label=outputState==true?"Çıkışı Pasif Et":"Çıkışı Aktif Et";if(!Equals(outputButton.Content,Localization.T(label)))outputButton.Content=label;if(paintedOutput!=outputState||outputButton.Background is null||!outputColorInitialized){outputButton.Background=Ui.Brush(outputState==true?"#B54452":"#177C66");paintedOutput=outputState;outputColorInitialized=true;}}}
}
public sealed class XYCanvas:FrameworkElement
{
    public XYDrawing? Drawing;public double Amplitude=4;
    public bool Editable;public event Action<Point[]>? StrokeCompleted;
    readonly List<Point> ink=new();bool dragging;
    Rect Plot{get{double side=Math.Max(1,Math.Min(ActualWidth-88,ActualHeight-42));return new((ActualWidth-side)/2+8,(ActualHeight-side)/2-2,side,side);}}
    Point Normal(Point p){var r=Plot;return new(Math.Clamp((p.X-r.Left)/r.Width*2-1,-1,1),Math.Clamp(1-(p.Y-r.Top)/r.Height*2,-1,1));}
    public XYCanvas()
    {
        MouseLeftButtonDown+=(_,e)=>{if(!Editable||!Plot.Contains(e.GetPosition(this)))return;ink.Clear();ink.Add(Normal(e.GetPosition(this)));dragging=true;CaptureMouse();e.Handled=true;InvalidateVisual();};
        MouseMove+=(_,e)=>{Cursor=Editable?System.Windows.Input.Cursors.Pen:System.Windows.Input.Cursors.Arrow;if(!dragging)return;if(!Editable){CancelInk();return;}var p=Normal(e.GetPosition(this));if((p-ink[^1]).Length>=.003&&ink.Count<10000)ink.Add(p);e.Handled=true;InvalidateVisual();};
        MouseLeftButtonUp+=(_,e)=>{if(!dragging)return;ink.Add(Normal(e.GetPosition(this)));var points=ink.ToArray();CancelInk();if(Editable)StrokeCompleted?.Invoke(points);e.Handled=true;};
        LostMouseCapture+=(_,_)=>{if(dragging)CancelInk();};IsVisibleChanged+=(_,_)=>{if(!IsVisible)CancelInk();};
    }
    void CancelInk(){dragging=false;ink.Clear();if(IsMouseCaptured)ReleaseMouseCapture();InvalidateVisual();}
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;if(w<100||h<100)return;dc.DrawRoundedRectangle(Ui.Brush("#09121E"),null,new Rect(0,0,w,h),7,7);double side=Math.Max(1,Math.Min(w-88,h-42)),left=(w-side)/2+8,top=(h-side)/2-2;var grid=new Pen(Ui.Brush("#24354A"),1);
        void Text(string s,double x,double y)=>dc.DrawText(new FormattedText(Localization.T(s),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),11,Ui.Brush("#A8B9CE"),VisualTreeHelper.GetDpi(this).PixelsPerDip),new(x,y));
        for(int i=0;i<=4;i++){double q=i/4d;dc.DrawLine(grid,new(left+side*q,top),new(left+side*q,top+side));dc.DrawLine(grid,new(left,top+side*q),new(left+side,top+side*q));}
        var axis=new Pen(Ui.Brush("#4D647D"),1);dc.DrawLine(axis,new(left,top+side/2),new(left+side,top+side/2));dc.DrawLine(axis,new(left+side/2,top),new(left+side/2,top+side));Text("Y · CH2",10,8);Text("X · CH1",w-60,h-19);
        Text($"+{Amplitude/2:0.##} V",left-42,top-4);Text("0",left-20,top+side/2-7);Text($"−{Amplitude/2:0.##} V",left-42,top+side-12);Text($"−{Amplitude/2:0.##}",left-6,top+side+7);Text($"+{Amplitude/2:0.##} V",left+side-25,top+side+7);
        if(Editable)Text("Fareyle Çiz",10,h-19);
        if(ink.Count>1){var stroke=new StreamGeometry();using(var pen=stroke.Open()){pen.BeginFigure(new(left+(ink[0].X+1)*side/2,top+(1-ink[0].Y)*side/2),false,false);foreach(var p in ink.Skip(1))pen.LineTo(new(left+(p.X+1)*side/2,top+(1-p.Y)*side/2),true,false);}dc.DrawGeometry(null,new Pen(Ui.Brush("#FFFFFF"),2),stroke);}
        if(Drawing is null)return;var geometry=new StreamGeometry();using(var c=geometry.Open())for(int i=0;i<2048;i++){double x=Amplitude==0?0:Drawing.X[i],y=Amplitude==0?0:Drawing.Y[i];var p=new Point(left+(x+1)*side/2,top+(1-y)*side/2);if(i==0)c.BeginFigure(p,false,true);else c.LineTo(p,true,false);}dc.DrawGeometry(null,new Pen(Ui.Brush("#3DD6C6"),2),geometry);
    }
}









