using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace MHS5200A.Studio;
public sealed class SweepPulsePanel
{
    public Grid Content {get;}=new(){Margin=new Thickness(0,8,0,0)};
    readonly DeviceClient client;readonly Func<Func<Task>,Task> run;readonly Action<DeviceState> show;readonly Action<string> notify;
    readonly TextBox start=new(){Text="1000"},end=new(){Text="10000"},seconds=new(){Text="10"},width=new(){Text="1000"},period=new(){Text="10000"},amplitude=new(){Text="5"};
    readonly ComboBox mode=new(){ItemsSource=new[]{"Doğrusal","Logaritmik"},SelectedIndex=0},channel=new(){ItemsSource=new[]{"CH1","CH2"},SelectedIndex=0};
    readonly TextBlock sweepStatus=Ui.Text("Cihazdan okunmadı",13,"#95AAC5"),pulseStatus=Ui.Text("Cihazdan okunmadı",13,"#95AAC5"),derived=Ui.Text("",13,"#95AAC5");
    readonly Button sweepStart,sweepStop,pulseStart,pulseStop;readonly StackPanel sweepFields=new(),pulseFields=new();readonly OperationPreview sweepPlot=new(false);readonly PulsePreview pulsePlot=new();
    readonly SweepTracker sweepTracker=new();
    readonly TextBlock sweepCounter=Ui.Text("Tur: 0",11,"#95AAC5");
    readonly TextBlock liveFrequency=Ui.Text("— Hz",22,"#3DD6C6");
    readonly DispatcherTimer frequencyTimer=new(){Interval=TimeSpan.FromMilliseconds(10)};
    bool polling;int monitorChannel=1;long monitorRevision,lastStatusPoll;
    bool busy,connected,sweepRunning,pulseRunning;
    public SweepPulsePanel(DeviceClient client,Func<Func<Task>,Task> run,Action<DeviceState> show,Action<string> notify)
    {
        this.client=client;this.run=run;this.show=show;this.notify=notify;
        Content.ColumnDefinitions.Add(new());Content.ColumnDefinitions.Add(new(){Width=new GridLength(12)});Content.ColumnDefinitions.Add(new());
        var left=Card("Frekans Taraması","SWEEP",sweepPlot,sweepFields);var right=Card("Darbe Üretimi","CH1 · AUTO PULSE",pulsePlot,pulseFields);var heading=(StackPanel)left.Children[0];var headingRow=new DockPanel();var meter=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(4,12,18,6)};meter.Children.Add(Ui.Text("ANLIK FREKANS",10,"#95AAC5"));meter.Children.Add(liveFrequency);var countRow=new DockPanel();var resetCount=Ui.Button("↺",()=>{sweepTracker.ResetCount();UpdateSweepCounter();});resetCount.ToolTip="İzlenen tur sayacını sıfırla";resetCount.Padding=new Thickness(4,0,4,0);resetCount.Margin=new Thickness(6,0,0,0);resetCount.Height=18;DockPanel.SetDock(resetCount,Dock.Right);countRow.Children.Add(resetCount);countRow.Children.Add(sweepCounter);meter.Children.Add(countRow);sweepCounter.ToolTip="Cihazdan okunan frekansın bitişten başlangıca dönüşleri sayılır. Sekme kapalıyken kaçırılan turlar tahmin edilmez.";meter.ToolTip="10 ms hedef aralığıyla sorgulanır; cihaz yanıtı uzarsa yeni sorgu bekler. Elektriksel çıkış ölçümü değildir.";DockPanel.SetDock(meter,Dock.Right);headingRow.Children.Add(meter);left.Children.Remove(heading);headingRow.Children.Add(heading);left.Children.Add(headingRow);
        Grid.SetColumn(right,2);Content.Children.Add(left);Content.Children.Add(right);
        Add(sweepFields,"Başlangıç Frekansı · Hz",start);Add(sweepFields,"Bitiş Frekansı · Hz",end);Add(sweepFields,"Tarama Süresi · s",seconds);Add(sweepFields,"Tarama Modu",mode);Add(sweepFields,"Tarama Kanalı",channel);
        Add(pulseFields,"Darbe Genişliği · ns",width);Add(pulseFields,"Periyot · ns",period);Add(pulseFields,"Genlik · Vpp",amplitude);
        derived.TextWrapping=TextWrapping.Wrap;pulseFields.Children.Add(derived);var note=Ui.Text("Üreticinin darbe modu CH1 çıkışını ve CH2 zamanlayıcısını kullanır. Her iki kanalın frekans ayarı değişir.",12,"#95AAC5");note.TextWrapping=TextWrapping.Wrap;note.Margin=new Thickness(0,15,0,0);pulseFields.Children.Add(note);
        sweepStart=Ui.Button("Taramayı Başlat",()=>Action(async()=>{var s=await client.StartSweepAsync(ReadSweep());Sync(s);show(await client.RefreshAsync(false));notify("Sweep başlatıldı; cihazdan doğrulandı.");}));
        sweepStop=Ui.Button("Durdur",()=>Action(async()=>{Sync(await client.StopSweepAsync());show(await client.RefreshAsync(false));notify("Sweep durduruldu.");}));
        pulseStart=Ui.Button("Darbeyi Başlat",()=>Action(async()=>{var p=ReadPulse();p.Validate();show(await client.StartPulseAsync(p));pulseRunning=true;notify("Darbe modu başlatıldı; cihazdan doğrulandı.");}));
        pulseStop=Ui.Button("Durdur",()=>Action(async()=>{show(await client.StopPulseAsync());pulseRunning=false;notify("Darbe modu durduruldu. Kanal ayarları cihazda korunuyor.");}));
        Footer(left,sweepStatus,sweepStart,sweepStop);Footer(right,pulseStatus,pulseStart,pulseStop);
        foreach(var t in new[]{start,end,seconds,width,period,amplitude}){t.TextChanged+=(_,_)=>Preview();t.PreviewMouseWheel+=(_,e)=>{if(!t.IsEnabled)return;e.Handled=true;DigitWheel.Adjust(t,e.Delta,0,t==amplitude?20:double.MaxValue,t==seconds?0:4);};}
        AmplitudeInput.Attach(amplitude,()=>20);
        frequencyTimer.Tick+=async(_,_)=>await PollFrequency();Content.Loaded+=(_,_)=>UpdateMonitor();Content.Unloaded+=(_,_)=>{frequencyTimer.Stop();sweepTracker.Suspend();monitorRevision++;};
        mode.SelectionChanged+=(_,_)=>Preview();Preview();SetConnected(false);
    }
    static Grid Card(string title,string tag,FrameworkElement plot,StackPanel fields){var g=new Grid{Background=Ui.Brush("#151F2E")};foreach(var h in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})g.RowDefinitions.Add(new(){Height=h});var heading=new StackPanel{Margin=new Thickness(18,14,18,10)};heading.Children.Add(Ui.Text(tag,11,"#3DD6C6"));heading.Children.Add(Ui.Text(title,23));g.Children.Add(heading);plot.Margin=new Thickness(16,0,16,10);Grid.SetRow(plot,1);g.Children.Add(plot);fields.Height=180;fields.Margin=new Thickness(18,4,18,8);Grid.SetRow(fields,2);g.Children.Add(fields);return g;}
    static void Add(StackPanel p,string label,Control input){var row=new Grid{Margin=new Thickness(0,0,0,5)};row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=new GridLength(150)});row.Children.Add(Ui.Text(label,13,"#A8B9CE"));input.Height=31;Grid.SetColumn(input,1);row.Children.Add(input);p.Children.Add(row);}
    static void Footer(Grid g,TextBlock status,Button start,Button stop){var p=new StackPanel{Margin=new Thickness(18,8,18,16)};p.Children.Add(status);var b=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};start.Background=Ui.Brush("#237E70");start.Width=155;stop.Width=100;b.Children.Add(start);b.Children.Add(stop);p.Children.Add(b);var hint=Ui.Text("Çıkış Anahtarı: Sinyal Kontrolü sekmesinde",11,"#8395AF");hint.Margin=new Thickness(0,10,0,0);p.Children.Add(hint);Grid.SetRow(p,3);g.Children.Add(p);}
    static bool Try(TextBox t,out double v)=>double.TryParse(t.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&double.IsFinite(v);
    static double Value(TextBox t){if(!Try(t,out double v))throw new ArgumentException("Sayısal alanları kontrol edin.");return v;}
    SweepState ReadSweep(){double duration=Value(seconds);if(duration!=Math.Truncate(duration))throw new ArgumentException("Süre tam saniye olmalı.");return new(Value(start),Value(end),checked((int)duration),mode.SelectedIndex,channel.SelectedIndex+1,false);}
    PulseSettings ReadPulse()=>new(Value(width),Value(period),Value(amplitude));
    void Preview(){try{var s=ReadSweep();DeviceClient.ValidateSweep(s);sweepPlot.A=s.Start;sweepPlot.B=s.End;sweepPlot.Duration=s.Seconds;sweepPlot.Log=s.Mode==1;sweepPlot.Label=$"{s.Start:N2} → {s.End:N2} Hz · {s.Seconds} s";sweepPlot.InvalidateVisual();}catch{}try{var p=ReadPulse();p.Validate();derived.Text=$"{p.Frequency:N2} Hz   ·   Duty %{p.Duty:N2}";pulsePlot.Update(p);pulsePlot.ToolTip="Parametrelerden hesaplanan ideal darbe önizlemesi · Y: −12…+12 V · X: 3 periyot";}catch(Exception ex){derived.Text=ex.Message;pulsePlot.Update(null);}}
    async Task Action(Func<Task> action){if(busy||!connected)return;busy=true;Enable();try{await run(action);}finally{busy=false;Enable();}}
    void Sync(SweepState s){start.Text=s.Start.ToString(CultureInfo.InvariantCulture);end.Text=s.End.ToString(CultureInfo.InvariantCulture);if(s.Seconds>0)seconds.Text=s.Seconds.ToString();if(s.Mode>=0)mode.SelectedIndex=s.Mode;channel.SelectedIndex=s.Channel-1;monitorChannel=s.Channel;monitorRevision++;if(s.Running&&!sweepRunning){sweepTracker.Begin(s.Start,s.End,s.Mode==1);sweepPlot.TraceProgress=null;}if(!s.Running)sweepTracker.Suspend();sweepRunning=s.Running;UpdateSweepCounter();if(!s.Running){liveFrequency.Text="— Hz";sweepPlot.CurrentFrequency=null;sweepPlot.InvalidateVisual();}Preview();UpdateMonitor();}
    public void SetConnected(bool value){if(!value){sweepRunning=pulseRunning=false;}connected=value;if(!value){sweepTracker.Begin(0,1,false);sweepPlot.TraceProgress=null;UpdateSweepCounter();monitorRevision++;liveFrequency.Text="— Hz";sweepPlot.CurrentFrequency=null;sweepPlot.InvalidateVisual();}Enable();UpdateMonitor();}
    internal void PreviewSweepPoint(){sweepPlot.CurrentFrequency=5500;sweepPlot.TraceProgress=.5;sweepCounter.Text="Tur: 3 · %50";liveFrequency.Text="5.500,00 Hz";sweepPlot.InvalidateVisual();}
    void UpdateSweepCounter(){sweepCounter.Text=$"Tur: {sweepTracker.Completed}"+(sweepRunning&&sweepTracker.Progress is double p?$" · %{p*100:0}":"");}
    void UpdateMonitor(){if(connected&&sweepRunning&&Content.IsLoaded)frequencyTimer.Start();else frequencyTimer.Stop();}
    async Task PollFrequency(){if(polling||busy||!connected||!sweepRunning||!Content.IsLoaded)return;polling=true;long revision=monitorRevision;try{bool checkStatus=Environment.TickCount64-lastStatusPoll>=250;if(checkStatus)lastStatusPoll=Environment.TickCount64;var reading=await client.ReadSweepFrequencyAsync(monitorChannel,checkStatus);if(revision!=monitorRevision||!connected||!Content.IsLoaded)return;liveFrequency.Text=$"{reading.Frequency:N2} Hz";sweepPlot.CurrentFrequency=reading.Running?reading.Frequency:null;if(reading.Running&&sweepTracker.Observe(reading.Frequency)){sweepPlot.TraceProgress=sweepTracker.Progress;UpdateSweepCounter();}sweepPlot.InvalidateVisual();liveFrequency.ToolTip=$"CH{reading.Channel} · Cihazdan Okundu · {DateTime.Now:HH:mm:ss.fff}";if(!reading.Running){sweepTracker.Suspend();sweepRunning=false;UpdateSweepCounter();Enable();UpdateMonitor();}}catch(Exception ex){if(revision==monitorRevision){sweepPlot.CurrentFrequency=null;sweepPlot.InvalidateVisual();sweepTracker.Suspend();liveFrequency.Text="Okunamadı";liveFrequency.ToolTip=ex.Message;frequencyTimer.Stop();}}finally{polling=false;}}
    void Enable(){sweepFields.IsEnabled=connected&&!busy&&!sweepRunning&&!pulseRunning;pulseFields.IsEnabled=connected&&!busy&&!pulseRunning&&!sweepRunning;sweepStart.IsEnabled=connected&&!busy&&!sweepRunning&&!pulseRunning;sweepStop.IsEnabled=connected&&!busy&&sweepRunning;pulseStart.IsEnabled=connected&&!busy&&!pulseRunning&&!sweepRunning;pulseStop.IsEnabled=connected&&!busy&&pulseRunning;sweepStatus.Text=sweepRunning?"● Tarama Çalışıyor":"● Tarama Durdu";pulseStatus.Text=pulseRunning?"● Darbe Üretimi Çalışıyor":"● Darbe Modu Kapalı";}
    public async Task Load(){if(!connected||busy)return;await Action(async()=>{Sync(await client.ReadSweepAsync());pulseRunning=await client.ReadPulseAsync();if(pulseRunning){var d=await client.RefreshAsync(false);if(d.Channels[0].Frequency>0&&d.Channels[1].Frequency>0){width.Text=(1e9/d.Channels[0].Frequency).ToString("0.##",CultureInfo.InvariantCulture);period.Text=(1e9/d.Channels[1].Frequency).ToString("0.##",CultureInfo.InvariantCulture);amplitude.Text=d.Channels[0].Amplitude.ToString(CultureInfo.InvariantCulture);}show(d);}notify("Sweep ve darbe durumu cihazdan okundu.");});}
}
public sealed class OperationPreview(bool pulse):FrameworkElement
{
    public double A=10,B=100;public bool Log;public string Label="";public double? CurrentFrequency,TraceProgress;
    internal static Point? SweepPoint(double start,double end,bool logarithmic,double frequency){if(!double.IsFinite(start)||!double.IsFinite(end)||!double.IsFinite(frequency)||start==end||frequency<Math.Min(start,end)||frequency>Math.Max(start,end))return null;if(logarithmic&&(start<=0||end<=0||frequency<=0))return null;double x=logarithmic?Math.Log(frequency/start)/Math.Log(end/start):(frequency-start)/(end-start);double y=(frequency-Math.Min(start,end))/Math.Abs(end-start);return new Point(x,y);}
    public double Duration=10;
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;if(w<100||h<70)return;
        dc.DrawRoundedRectangle(Ui.Brush("#09121E"),null,new Rect(0,0,w,h),7,7);
        double l=pulse?22:76,r=w-20,t=pulse?32:27,b=h-(pulse?24:40);if(b<=t)return;
        FormattedText Text(string value,int size=11,string color="#BDD0E8")=>new(Localization.T(value),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,Ui.Brush(color),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        void Draw(string value,double x,double y,int size=11,string color="#BDD0E8")=>dc.DrawText(Text(value,size,color),new Point(x,y));
        var grid=new Pen(Ui.Brush("#24354A"),1);
        for(int i=0;i<=4;i++){double y=t+(b-t)*i/4;dc.DrawLine(grid,new(l,y),new(r,y));}
        for(int i=0;i<=8;i++){double x=l+(r-l)*i/8;dc.DrawLine(grid,new(x,t),new(x,b));}
        var geo=new StreamGeometry();using(var c=geo.Open()){
            c.BeginFigure(new(l,!pulse&&B<A?t:b),false,false);
            if(pulse){double duty=Math.Clamp(A/100,.001,.999);for(int i=0;i<3;i++){double x=l+(r-l)*i/3,dx=(r-l)/3;c.LineTo(new(x,t),true,false);c.LineTo(new(x+dx*duty,t),true,false);c.LineTo(new(x+dx*duty,b),true,false);c.LineTo(new(x+dx,b),true,false);}}
            else for(int i=0;i<=100;i++){double q=i/100d,ratio=Log?(Math.Pow(B/A,q)*A-A)/(B-A):q;if(B<A)ratio=1-ratio;c.LineTo(new(l+(r-l)*q,b-(b-t)*ratio),true,false);}
        }
        dc.DrawGeometry(null,new Pen(Ui.Brush(pulse?"#B09BFF":TraceProgress.HasValue?"#344D5B":"#3DD6C6"),2),geo);
        if(!pulse&&TraceProgress is double progress){progress=Math.Clamp(progress,0,1);var trace=new StreamGeometry();using(var c=trace.Open()){for(int i=0;i<=100;i++){double q=progress*i/100,traceHz=Log?A*Math.Pow(B/A,q):A+(B-A)*q;double y=(traceHz-Math.Min(A,B))/Math.Abs(B-A);var point=new Point(l+(r-l)*q,b-(b-t)*y);if(i==0)c.BeginFigure(point,false,false);else c.LineTo(point,true,false);}}dc.DrawGeometry(null,new Pen(Ui.Brush("#3DD6C6"),3),trace);}
        if(pulse){Draw(Label,16,8,12);return;}
        dc.DrawLine(new Pen(Ui.Brush("#6D829A"),1),new(l,t),new(l,b));dc.DrawLine(new Pen(Ui.Brush("#6D829A"),1),new(l,b),new(r,b));
        Draw("Frekans (Hz)",12,6,12);var xTitle=Text("Zaman (s)",12);dc.DrawText(xTitle,new Point((l+r-xTitle.Width)/2,h-18));
        foreach(var item in new[]{(Value:Math.Max(A,B),Y:t),(Value:Math.Min(A,B),Y:b)}){var tick=Text(item.Value.ToString("0.##"));dc.DrawText(tick,new Point(l-tick.Width-8,item.Y-tick.Height/2));}
        Draw("0",l-3,b+4);var endTime=Text(Duration.ToString("0.##"));dc.DrawText(endTime,new Point(r-endTime.Width/2,b+4));
        if(CurrentFrequency is double frequency&&SweepPoint(A,B,Log,frequency) is Point normalized){
            var point=new Point(l+(r-l)*normalized.X,b-(b-t)*normalized.Y);
            var guide=new Pen(Ui.Brush("#8FDCD4"),1.3){DashStyle=DashStyles.Dot};
            dc.DrawLine(guide,new Point(l,point.Y),point);dc.DrawLine(guide,point,new Point(point.X,b));
            dc.DrawEllipse(Ui.Brush("#3DD6C6"),new Pen(Brushes.White,2),point,5,5);
        }
    }
}










