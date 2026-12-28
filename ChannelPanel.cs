using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace MHS5200A.Studio;
public sealed class ChannelPanel
{
    public Grid Content {get;}=new();
    readonly int channel;
    readonly ComboBox wave=new(){ItemsSource=new[]{"Sinüs","Kare","Üçgen","Testere ↑","Testere ↓"}.Concat(Enumerable.Range(0,16).Select(i=>"Arbitrary "+i)).ToArray(),SelectedIndex=0};
    readonly TextBox frequency=new(){Text="1000"}, amplitude=new(){Text="5"}, offset=new(){Text="0"}, duty=new(){Text="50"};
    readonly StatusSwitch atten=new("−20 dB"),invert=new("Tersle");
    readonly ComboBox yscale=new(){ItemsSource=new[]{"Auto","±1 V","±5 V","±12 V"},SelectedIndex=3,Width=80};
    readonly ComboBox time=new(){ItemsSource=new[]{"0,1 ms","0,5 ms","1 ms","2 ms","10 ms","100 ms"},SelectedIndex=3,Width=85};
    readonly TextBlock error=Ui.Text("Bağlantı bekleniyor",11,"#F3B77B"),readback=Ui.Text("",11,"#8395AF");
    readonly WavePreview chart=new(){MinHeight=98,Margin=new Thickness(0,6,0,4)};
    readonly Func<int,ChannelState,Task<ChannelState>> send;
    readonly DispatcherTimer timer=new();
    readonly List<Control> hardware=[];
    bool loading,enabled,sending,dirty,enabledInitialized;
    ChannelState? rendered; double renderedPhase,renderedRange,renderedSeconds;
    bool? inversionSupported;
    long revision;
    double phase;
    public bool Pending=>dirty||sending;
    public event Action? ActivityChanged;
    public event Action? PreviewChanged;
    public event Action<string>? Notice;
    public long Revision=>revision;
    public ChannelPanel(int channel,string color,Func<int,ChannelState,Task<ChannelState>> send,Func<int,ArbitraryWaveform?>? arbitraryResolver=null)
    {
        this.channel=channel;this.send=send;chart.Accent=Ui.Brush(color);chart.ResolveArbitrary=arbitraryResolver;
        for(int i=0;i<8;i++)Content.RowDefinitions.Add(new(){Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto});
        
        var header=new DockPanel();header.Children.Add(Ui.Text($"CH{channel}",21,color));readback.HorizontalAlignment=HorizontalAlignment.Right;header.Children.Add(readback);Add(header,0);
        wave.Margin=new Thickness(0,6,0,0);Add(wave,1);Add(chart,2);
        var graph=new WrapPanel{Margin=new Thickness(0,2,0,6)};
        foreach(var pair in new[]{("Zaman ",time),("  Volt ",yscale)}){graph.Children.Add(Ui.Text(pair.Item1,11,"#8395AF"));graph.Children.Add(pair.Item2);}
        graph.ToolTip="Yalnızca grafik: zaman penceresi ve dikey ölçek. Cihaza komut göndermez.";Add(graph,3);
        var fields=new Grid();fields.ColumnDefinitions.Add(new());fields.ColumnDefinitions.Add(new());fields.RowDefinitions.Add(new());fields.RowDefinitions.Add(new());
        Field(fields,"FREKANS · Hz",frequency,0,0);Field(fields,"GENLİK · Vpp",amplitude,0,1);Field(fields,"DUTY · %",duty,1,0);Field(fields,"OFFSET · %",offset,1,1);Add(fields,4);
        var flags=new WrapPanel{Margin=new Thickness(0,5,0,0)};flags.Children.Add(atten);flags.Children.Add(invert);Add(flags,5);
        hardware.AddRange([wave,frequency,amplitude,offset,duty,atten,invert]);
        timer.Interval=TimeSpan.FromMilliseconds(50);timer.Tick+=async(_,_)=>{timer.Stop();await Flush();};
        foreach(var t in new[]{frequency,amplitude,offset,duty}){
            t.TextChanged+=(_,_)=>Changed(false);
            t.PreviewMouseWheel+=(_,e)=>{e.Handled=true;if(enabled)Increment(t,Math.Sign(e.Delta)*Math.Max(1,Math.Abs(e.Delta)/120));};
            t.KeyDown+=async(_,e)=>{if(e.Key==Key.Enter){timer.Stop();await Flush();e.Handled=true;}};
        }
        AmplitudeInput.Attach(amplitude,()=>atten.Value==true?2:20);
        wave.SelectionChanged+=(_,_)=>Changed(true);
        invert.Click+=(_,_)=>{invert.SetState(invert.Value!=true);Changed(true);};atten.Click+=(_,_)=>SetAttenuation(atten.Value!=true);
        foreach(var c in new[]{yscale,time})c.SelectionChanged+=(_,_)=>Preview();
        Preview();SetEnabled(false);
    }
    public void MountPhase(UIElement element){Add(element,6);}
    public void Compare(ChannelState first,ChannelState second,double phase,bool visible)
    {
        if(!visible){if(chart.Overlay){chart.Overlay=false;chart.InvalidateVisual();}return;}
        if(chart.Overlay==visible&&chart.First==first&&chart.Second==second&&chart.ComparisonPhase==phase)return;
        chart.Overlay=visible;chart.First=first;chart.Second=second;chart.ComparisonPhase=phase;chart.InvalidateVisual();
    }
    public WavePreview PreviewElement=>chart;
    public void RefreshArbitrary()=>chart.InvalidateVisual();
    void Add(UIElement element,int row){Grid.SetRow(element,row);Content.Children.Add(element);}
    static void Field(Grid grid,string label,TextBox input,int row,int column){var p=new StackPanel{Margin=new Thickness(0,0,column==0?10:0,5)};p.Children.Add(Ui.Text(label,10,"#8395AF"));p.Children.Add(input);input.Margin=new Thickness(0,3,0,0);input.ToolTip="Yazarak veya fare tekerleğiyle değiştirin. Geçerli değer doğrudan cihaza gönderilir.";Grid.SetRow(p,row);Grid.SetColumn(p,column);grid.Children.Add(p);}
    static double Value(TextBox t)=>double.Parse(t.Text.Replace(',','.'),CultureInfo.InvariantCulture);
    public ChannelState Read(){int w=wave.SelectedIndex;var s=new ChannelState(w<5?w:w+95,Value(frequency),Value(amplitude),checked((int)Value(offset)),Value(duty),atten.Value==true,inversionSupported.HasValue?invert.Value:null);if(Value(offset)!=s.Offset)throw new ArgumentException("Offset tam yüzde olmalı.");Protocol.Validate(s);return s;}
    public void Sync(ChannelState s,double newPhase,bool force=false)
    {
        phase=newPhase;
        readback.Text=$"{s.Frequency:N2} Hz · {s.Amplitude:N3} Vpp";
        if(!dirty||force)Load(s,newPhase);
        else Preview();
    }
    public void Load(ChannelState s,double newPhase,bool fromDevice=true)
    {
        loading=true;timer.Stop();phase=newPhase;inversionSupported=s.Inverted;
        wave.SelectedIndex=s.Wave<5?s.Wave:s.Wave-95;DigitWheel.SyncText(frequency,s.Frequency,"0.##");DigitWheel.SyncText(amplitude,s.Amplitude,"0.###");DigitWheel.SyncText(offset,s.Offset,"0");DigitWheel.SyncText(duty,s.Duty,"0.#");atten.SetState(s.Attenuated);invert.SetState(s.Inverted);
        dirty=false;loading=false;Preview();error.Text=fromDevice?"Cihazla eşleşiyor · Tekerlek ile anlık ayar":"Profil yüklendi";
    }
    public void LoadAndSend(ChannelState s,double newPhase){Load(s,newPhase,false);Changed(true);}
    public void SetEnabled(bool value){if(enabledInitialized&&enabled==value){invert.IsEnabled=value&&inversionSupported.HasValue;return;}enabledInitialized=true;enabled=value;foreach(var c in hardware)c.IsEnabled=value;invert.IsEnabled=value&&inversionSupported.HasValue;if(!value){timer.Stop();dirty=false;error.Text="Bağlantı bekleniyor";}}
    void SetAttenuation(bool value){if(atten.Value==value)return;atten.SetState(value);AttenuationChanged();}
    void AttenuationChanged(){if(loading)return;try{var scaled=Value(amplitude)*(atten.Value==true?.1:10);loading=true;amplitude.Text=scaled.ToString("0.###",CultureInfo.InvariantCulture);}catch(Exception ex){error.Text=ex.Message;return;}finally{loading=false;}Changed(true);}
    void Changed(bool immediate)
    {
        if(loading)return;revision++;dirty=true;Preview();ActivityChanged?.Invoke();
        timer.Stop();if(enabled){timer.Interval=TimeSpan.FromMilliseconds(immediate?1:50);timer.Start();}
    }
    void Preview(){try{chart.Settings=Read();chart.Phase=phase;chart.Range=yscale.SelectedIndex switch {1=>1,2=>5,3=>12,_=>0};chart.Seconds=new[]{.0001,.0005,.001,.002,.01,.1}[time.SelectedIndex];if(rendered!=chart.Settings||renderedPhase!=chart.Phase||renderedRange!=chart.Range||renderedSeconds!=chart.Seconds){rendered=chart.Settings;renderedPhase=chart.Phase;renderedRange=chart.Range;renderedSeconds=chart.Seconds;chart.InvalidateVisual();}if(dirty)error.Text="Gönderim bekleniyor…";}catch(Exception ex){error.Text=ex is FormatException?"Geçerli bir sayı girin.":ex.Message;}error.ToolTip=error.Text;if(dirty)Notice?.Invoke($"CH{channel}: "+error.Text);PreviewChanged?.Invoke();}

    void Increment(TextBox box,int sign)
    {
        double min=box==offset?-120:0,max=box==frequency?25_000_000:box==amplitude?(atten.Value==true?2:20):box==duty?99.9:120;
        if(DigitWheel.Adjust(box,sign*120,min,max,box==offset?0:box==duty?1:box==frequency?2:3)){timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(1);timer.Start();}
    }
    async Task Flush()
    {
        if(sending||!enabled||!dirty)return;sending=true;
        try{while(enabled&&dirty){ChannelState target;try{target=Read();}catch{dirty=false;break;}long sentRevision=revision;
            try{var actual=await send(channel,target);if(revision==sentRevision){dirty=false;Load(actual,phase);readback.Text=$"{actual.Frequency:N2} Hz · {actual.Amplitude:N3} Vpp";} }
            catch(Exception ex){dirty=false;error.Text="Gönderilemedi: "+ex.Message;error.ToolTip=error.Text;Notice?.Invoke($"CH{channel}: "+error.Text);break;}
        }}finally{sending=false;ActivityChanged?.Invoke();}
    }
    // Deterministic integration checks use the same event and wheel paths as the UI.
    public void TestEdit(string field,string value){(field switch {"frequency"=>frequency,"amplitude"=>amplitude,"duty"=>duty,_=>offset}).Text=value;}
    public void TestWheel(string field,int delta){var box=field switch {"frequency"=>frequency,"amplitude"=>amplitude,"duty"=>duty,_=>offset};var e=new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,delta){RoutedEvent=Mouse.PreviewMouseWheelEvent};box.RaiseEvent(e);}
    public void TestWheelAtExponent(string field,int delta,int exponent){var box=field switch{"frequency"=>frequency,"amplitude"=>amplitude,"duty"=>duty,_=>offset};DigitWheel.SelectDigit(box,exponent);TestWheel(field,delta);}
    public Task TestFlush()=>Flush();
    public void TestAttenuation(bool value)=>SetAttenuation(value);
    public void TestInvert()=>invert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    public void TestGraph(){yscale.SelectedIndex=2;time.SelectedIndex=4;}
}
public class WavePreview : FrameworkElement
{
    public Brush Accent {get;set;}=Brushes.Turquoise;
    public bool Overlay {get;set;}
    public Func<int,ArbitraryWaveform?>? ResolveArbitrary {get;set;}
    public ChannelState? First {get;set;}
    public ChannelState? Second {get;set;}
    public double ComparisonPhase {get;set;}
    public ChannelState? Settings {get;set;}
    const int Samples=1024;
    public double Phase {get;set;}
    public double Range {get;set;}=12;
    public double Seconds {get;set;}=.002;
    public static double Voltage(ChannelState s,double seconds,double phase,ArbitraryWaveform? arbitrary=null)
    {
        double t=(seconds*s.Frequency+phase/360)%1;
        double y=s.Wave>=100?(arbitrary is not null&&arbitrary.Slot==s.Wave-100?arbitrary.NormalizedAt(t):throw new InvalidOperationException("Arb verisi okunmadı.")):s.Wave switch {1=>t<s.Duty/100?1:-1,2=>1-4*Math.Abs(t-.5),3=>2*t-1,4=>1-2*t,_=>Math.Sin(t*2*Math.PI)};
        if(s.Inverted==true)y=-y;return (y+s.Offset/100.0)*s.Amplitude/2;
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;if(w<45||h<45)return;
        dc.DrawRoundedRectangle(Ui.Brush("#0A121E"),null,new Rect(0,0,w,h),7,7);
        double left=68,top=26,pw=w-left-14,ph=h-top-28;
        var pen=new Pen(Ui.Brush("#1E2C3E"),1);for(int i=0;i<=10;i++)dc.DrawLine(pen,new(left+i*pw/10,top),new(left+i*pw/10,top+ph));for(int i=0;i<=4;i++)dc.DrawLine(pen,new(left,top+i*ph/4),new(left+pw,top+i*ph/4));
        if(Settings is not {} s)return;
        double range=Range>0?Range:Math.Max(.1,(Math.Abs(s.Offset/100.0*s.Amplitude/2)+s.Amplitude/2)*1.2);
        if(Overlay&&Range<=0&&First is {} f&&Second is {} sec)range=Math.Max(.1,Math.Max((Math.Abs(f.Offset/100.0)+1)*f.Amplitude/2,(Math.Abs(sec.Offset/100.0)+1)*sec.Amplitude/2)*1.2);
        range=Math.Min(12,range);
        void Label(string text,double x,double y)=>dc.DrawText(new FormattedText(Localization.T(text),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),12,Ui.Brush("#BDD0E6"),VisualTreeHelper.GetDpi(this).PixelsPerDip),new(x,y));
        Label($"{range:0.#}",16,top-5);Label("0 V",16,top+ph/2-5);Label($"−{range:0.#}",16,top+ph-8);for(int tick=0;tick<4;tick++)Label($"{Seconds*1000*tick/4:0.###}",left+pw*tick/4-5,top+ph+5);Label($"{Seconds*1000:0.###} ms",w-62,top+ph+5);
        void DrawWave(ChannelState wave,double phase,Brush color)
        {
            var arbitrary=wave.Wave>=100?ResolveArbitrary?.Invoke(wave.Wave-100):null;if(wave.Wave>=100&&arbitrary is null)return;
            var geom=new StreamGeometry();bool drawing=false;using(var ctx=geom.Open())for(int i=0;i<=Samples;i++){double seconds=i/(double)Samples*Seconds;double samplePhase=(seconds*wave.Frequency+phase/360)%1;if(arbitrary is not null&&!arbitrary.TryNormalizedAt(samplePhase,out _)){drawing=false;continue;}var p=new Point(left+i/(double)Samples*pw,top+ph/2-Voltage(wave,seconds,phase,arbitrary)/range*ph/2);if(!drawing){ctx.BeginFigure(p,false,false);drawing=true;}else ctx.LineTo(p,true,false);}
            dc.PushClip(new RectangleGeometry(new Rect(left,top,pw,ph)));dc.DrawGeometry(null,new Pen(color,2),geom);dc.Pop();
        }
        if(Overlay&&First is {} first&&Second is {} second){
            dc.DrawLine(new Pen(Ui.Brush("#3DD6C6"),3),new(left,14),new(left+18,14));Label("CH1",left+24,5);
            dc.DrawLine(new Pen(Ui.Brush("#B09BFF"),3),new(left+85,14),new(left+103,14));Label($"CH2 · {ComparisonPhase:0}°",left+109,5);
            DrawWave(first,0,Ui.Brush("#3DD6C6"));DrawWave(second,ComparisonPhase,Ui.Brush("#B09BFF"));
        }else if(s.Wave>=100&&ResolveArbitrary?.Invoke(s.Wave-100) is null)Label("Arb verisi yok · Cihazdan Yenile",left+4,top+ph/2);
        else {DrawWave(s,Phase,Accent);if(s.Wave>=100&&ResolveArbitrary?.Invoke(s.Wave-100) is {} data){Label(data.IsErased?$"Arb {data.Slot:00} · Boş Yuva":$"Arb {data.Slot:00} · {data.ReceivedSamples}/{data.Count} örnek",left,5);if(data.IsErased)Label("Kayıtlı dalga yok (0xFFFF)",left+8,top+ph/2-6);else if(data.HasErasedSamples)Label(data.IsComplete?"Bellekte boş örnekler var":"Okunan bölüm boş; tarama sürüyor…",left+8,top+ph/2-6);}}
        double cycles=s.Frequency*Seconds;if(cycles>Samples/8.0)Label("Görünüm yoğun: T aralığını küçültün",left+8,top+3);
    }
}























