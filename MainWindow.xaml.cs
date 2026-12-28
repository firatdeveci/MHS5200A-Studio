using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MHS5200A.Studio;

public partial class MainWindow : Window
{
    readonly DeviceClient client=new();
    readonly SemaphoreSlim operations=new(1,1);
    readonly List<ChannelPanel> channels=[];
    readonly ComboBox ports=new(){Width=100};
    readonly StackPanel connectionSettings=new(){Orientation=Orientation.Horizontal};
    readonly TextBlock connection=new(){Text="● BAĞLI DEĞİL",Foreground=Brushes.SandyBrown,VerticalAlignment=VerticalAlignment.Center};
    readonly TextBlock status=Ui.Text("COM portunu seçip bağlanın. Bağlantı mevcut ayarları okur.",11,"#8395AF");
    readonly TextBox phase=new(){Text="0",Width=62};
    readonly TextBox log=new(){IsReadOnly=true,FontFamily=new FontFamily("Consolas"),FontSize=12,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly WrapPanel global=new();
    readonly SweepPulsePanel sweepPanel;
    readonly WaveEditorPanel waveEditor;
    readonly XYPanel xyPanel;
    readonly Dictionary<int,Button> phasePresets=[];
    readonly Dictionary<int,Task> waveformLoads=[];
    readonly TextBlock deviceInfo=Ui.Text("Port: — · Seri No: —",11,"#95AAC5");
    readonly Queue<string> recentLog=new();
    readonly object logLock=new();
    readonly DispatcherTimer logTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
    readonly HashSet<Button> switching=[];
    bool logOpen;
    long logVersion,displayedLogVersion=-1;
    bool comparing,updatingComparison;
    readonly DispatcherTimer phaseTimer=new(){Interval=TimeSpan.FromMilliseconds(50)};
    Button output=null!,trace=null!,power=null!,selected=null!,connect=null!,refresh=null!,scan=null!;
    DeviceState? state;
    int outstanding;
    bool closing,loadingPhase,phaseDirty,phaseSending;
    long phaseRevision;
    bool Busy=>outstanding>0;
    public MainWindow()
    {
        InitializeComponent();
        foreach(var h in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})Root.RowDefinitions.Add(new(){Height=h});
        connection.Margin=new Thickness(0,0,16,0);
        var connectionRow=new DockPanel();connectionSettings.Children.Add(Ui.Text("Port  ",11,"#8395AF"));connectionSettings.Children.Add(ports);ports.Margin=new Thickness(0,0,8,0);scan=Ui.Button("Portları Tara",ScanPorts);connectionSettings.Children.Add(scan);connectionSettings.Children.Add(Ui.Text("57600 · 8N1",11,"#8395AF"));connectionRow.Children.Add(connectionSettings);
        var connectionActions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};connect=Ui.Button("Bağlan",()=>Connect());refresh=Ui.Button("Cihazdan Yenile",()=>Run(async()=>{if(channels.Any(c=>c.Pending)||phaseDirty){Notify("Gönderim sürüyor; tamamlanınca yeniden yenileyin.");return;}Show(await client.RefreshAsync(false),true);QueueArbitraryLoads(true);Notify("Cihaz ayarları okundu; Arb verisi arka planda yenileniyor.");}));refresh.ToolTip="Cihazın ön panelinde değiştirdiğiniz değerleri uygulamaya yeniden okur.";var language=new ComboBox{ItemsSource=new[]{"Türkçe","English"},SelectedIndex=Localization.English?1:0,Width=102,Margin=new Thickness(0,0,12,0),ToolTip="Türkçe / English",VerticalAlignment=VerticalAlignment.Center};language.SelectionChanged+=(_,_)=>Localization.SetLanguage(language.SelectedIndex==1);connectionActions.Children.Add(language);connectionActions.Children.Add(connection);connectionActions.Children.Add(connect);connectionActions.Children.Add(refresh);connectionRow.Children.Add(connectionActions);
        var group=new GroupBox{Header="Bağlantı",Foreground=Ui.Brush("#95AAC5"),BorderBrush=Ui.Brush("#2B3A50"),Padding=new Thickness(10,5,6,7),Margin=new Thickness(0,0,0,8),Content=connectionRow};Grid.SetRow(group,0);Root.Children.Add(group);
        var tabs=new TabControl{Background=Brushes.Transparent,BorderThickness=new Thickness(0)};
        var cards=new Grid{Margin=new Thickness(0,8,0,0)};cards.ColumnDefinitions.Add(new());cards.ColumnDefinitions.Add(new(){Width=new GridLength(12)});cards.ColumnDefinitions.Add(new());
        for(int i=1;i<=2;i++){
            var panel=new ChannelPanel(i,i==1?"#3DD6C6":"#B09BFF",async(ch,target)=>{
                var actual=await Execute(()=>client.ApplyAsync(ch,target));Show(actual);Notify($"CH{ch}: anlık değişiklik cihazdan doğrulandı.");return actual.Channels[ch-1];
            },slot=>client.GetArbitraryWaveform(slot));channels.Add(panel);panel.ActivityChanged+=UpdateEnabled;panel.PreviewChanged+=UpdateComparison;panel.Notice+=Notify;
            var border=new Border{Background=Ui.Brush("#151F2E"),CornerRadius=new CornerRadius(10),Padding=new Thickness(14,10,14,10),Child=panel.Content};Grid.SetColumn(border,(i-1)*2);cards.Children.Add(border);
        }
        var signalTab=new Grid();signalTab.RowDefinitions.Add(new());signalTab.RowDefinitions.Add(new(){Height=GridLength.Auto});signalTab.Children.Add(cards);tabs.Items.Add(new TabItem{Header="01   Sinyal Kontrolü",Content=signalTab});
        sweepPanel=new SweepPulsePanel(client,Run,s=>Show(s),Notify);tabs.Items.Add(new TabItem{Header="02   Sweep & Darbe",Content=sweepPanel.Content});tabs.SelectionChanged+=async(_,e)=>{if(e.Source==tabs&&tabs.SelectedIndex==1)await sweepPanel.Load();};
        waveEditor=new WaveEditorPanel(client,Run,s=>Show(s),Notify);tabs.Items.Add(new TabItem{Header="03   Dalga Editörü",Content=waveEditor.Content});
        xyPanel=new XYPanel(client,Run,s=>Show(s),Notify);tabs.Items.Add(new TabItem{Header="04   XY Çizim",Content=xyPanel.Content});
        Grid.SetRow(tabs,1);Root.Children.Add(tabs);
        global.Margin=new Thickness(0,10,0,4);
        output=new StatusSwitch("Çıkış");output.Click+=async(_,_)=>await Switch(output,":s1b",state?.Output);trace=new StatusSwitch("Takip");trace.Click+=async(_,_)=>await Switch(trace,":s3b",state?.Trace);power=new StatusSwitch("Power Out");power.ToolTip="Cihazda opsiyonel güç amplifikatörü varsa bu modülün çıkışını açar/kapatır. Cihazın ana güç düğmesi değildir.";power.Click+=async(_,_)=>await Switch(power,":s9b",state?.Power);selected=new ChannelSwitch();((ChannelSwitch)selected).Requested+=async target=>await SelectChannel(target);foreach(var b in new[]{output,trace,power})global.Children.Add(b);var channelSelection=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8,0,0,0)};channelSelection.Children.Add(Ui.Text("Kanal Seçimi  ",12,"#95AAC5"));channelSelection.Children.Add(selected);
        var phaseRow=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center};phaseRow.Children.Add(Ui.Text("Faz · °  ",12,"#95AAC5"));phaseRow.Children.Add(phase);phase.Padding=new Thickness(5);phase.FontSize=14;phase.ToolTip="Yazarak veya tekerlekle ayarlayın. Odaktayken iki grafikte CH1 + CH2 görünür.";
        foreach(int degrees in new[]{0,90,180,270}){var preset=Ui.Button(degrees+"°",()=>SelectPhasePreset(degrees));preset.Width=42;preset.Height=34;preset.Padding=new Thickness(0);preset.Margin=new Thickness(4,0,0,0);preset.Focusable=false;phasePresets[degrees]=preset;phaseRow.Children.Add(preset);}
        channelSelection.Children.Add(phaseRow);global.Children.Add(channelSelection);Grid.SetRow(global,1);signalTab.Children.Add(global);
        phase.GotKeyboardFocus+=(_,_)=>{comparing=true;UpdateComparison();};phase.LostKeyboardFocus+=(_,_)=>{comparing=false;UpdateComparison();};phase.TextChanged+=(_,_)=>PhaseChanged(false);phase.PreviewMouseWheel+=(_,e)=>{e.Handled=true;if(!client.Connected)return;DigitWheel.Adjust(phase,e.Delta,0,360,0);phaseTimer.Stop();phaseTimer.Interval=TimeSpan.FromMilliseconds(1);phaseTimer.Start();};phase.KeyDown+=async(_,e)=>{if(e.Key==Key.Enter){phaseTimer.Stop();await FlushPhase();e.Handled=true;}};phaseTimer.Tick+=async(_,_)=>{phaseTimer.Stop();await FlushPhase();};
        status.TextTrimming=TextTrimming.CharacterEllipsis;status.Margin=new Thickness(18,3,0,0);var statusBar=new DockPanel{Margin=new Thickness(0,5,0,0)};deviceInfo.Margin=new Thickness(0,3,0,0);DockPanel.SetDock(deviceInfo,Dock.Left);var logButton=Ui.Button("Günlük ☰",ShowLog);logButton.Margin=new Thickness(10,0,0,0);logButton.Padding=new Thickness(10,4,10,4);DockPanel.SetDock(logButton,Dock.Right);statusBar.Children.Add(logButton);statusBar.Children.Add(deviceInfo);statusBar.Children.Add(status);Grid.SetRow(statusBar,2);Root.Children.Add(statusBar);
        client.Log+=s=>{lock(logLock){recentLog.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff")+" "+s);while(recentLog.Count>500)recentLog.Dequeue();logVersion++;}};logTimer.Tick+=(_,_)=>UpdateLog();
        client.Progress+=message=>Dispatcher.BeginInvoke(()=>Notify(message));client.ArbitraryLoaded+=()=>Dispatcher.BeginInvoke(()=>{foreach(var c in channels)c.RefreshArbitrary();UpdateComparison();});
        LogBody.Content=log;ScanPorts();UpdateEnabled();
        Closing+=(_,e)=>{if(Busy){e.Cancel=true;Notify("Son değişiklik cihaza gönderiliyor; tamamlanınca kapatabilirsiniz.");}else{closing=true;xyPanel.Stop();waveEditor.Stop();phaseTimer.Stop();logTimer.Stop();foreach(var c in channels)c.SetEnabled(false);client.Dispose();}};
        Loaded+=(_,_)=>Localization.ObserveTree(this);
        tabs.SelectionChanged+=(_,e)=>{if(e.Source==tabs)Dispatcher.BeginInvoke(()=>Localization.ObserveTree(this));};
        ContentRendered+=async(_,_)=>{
            var args=Environment.GetCommandLineArgs();if(args.Contains("--connect-com4"))await Connect("COM4");if(args.Contains("--preview-phase")){Show(new DeviceState("ÖNİZLEME",[new(0,1000,10,0,50,false,false),new(0,1000,10,0,50,false,false)],false,1,false,false,90),true);comparing=true;UpdateComparison();connection.Text="● ÖNİZLEME";Notify("Faz karşılaştırması önizlemesi · Donanım bağlantısı yok.");}
            if(args.Contains("--preview-log")){lock(logLock){recentLog.Enqueue("12:30:00 → :s1b1");recentLog.Enqueue("12:30:00 ← ok");recentLog.Enqueue("12:30:00 → :r1b");recentLog.Enqueue("12:30:00 ← :r1b1");logVersion++;}ShowLog();}
            if(args.Contains("--tab2"))tabs.SelectedIndex=1;if(args.Contains("--tab3"))tabs.SelectedIndex=2;if(args.Contains("--tab4"))tabs.SelectedIndex=3;if(args.Contains("--preview-sweep-point")){tabs.SelectedIndex=1;sweepPanel.PreviewSweepPoint();Notify("Grafik önizlemesi · Donanım bağlantısı yok.");}
            int xyShape=Array.IndexOf(args,"--xy-shape");if(xyShape>=0){xyPanel.PreviewShape(int.Parse(args[xyShape+1]));tabs.SelectedIndex=3;}
            if(args.Contains("--xy-mouse")){xyPanel.PreviewMouse();tabs.SelectedIndex=3;}int xyText=Array.IndexOf(args,"--xy-text");if(xyText>=0){xyPanel.PreviewText(args[xyText+1]);tabs.SelectedIndex=3;}int xyImage=Array.IndexOf(args,"--xy-image");if(xyImage>=0){await xyPanel.PreviewImage(args[xyImage+1]);tabs.SelectedIndex=3;}
            int size=Array.IndexOf(args,"--size");if(size>=0&&size+2<args.Length){Width=int.Parse(args[size+1]);Height=int.Parse(args[size+2]);}
            int polarityCheck=Array.IndexOf(args,"--arb-polarity-check");if(polarityCheck>=0){var before=await client.RefreshAsync(false);int slot=before.Channels[0].Wave-100;if(slot is <0 or >15)throw new InvalidOperationException("CH1 üzerinde Arb seçili değil.");var actual=await client.SelectArbitraryAsync(1,slot,true);var expected=(ChannelState[])before.Channels.Clone();expected[0]=expected[0] with{Inverted=false};bool same=expected.SequenceEqual(actual.Channels)&&before.Output==actual.Output&&before.Trace==actual.Trace&&before.Phase==actual.Phase&&before.Power==actual.Power&&before.SelectedChannel==actual.SelectedChannel;File.WriteAllText(args[polarityCheck+1],JsonSerializer.Serialize(new{Passed=same&&actual.Channels[0].Inverted==false,Slot=slot,BeforeInverted=before.Channels[0].Inverted,AfterInverted=actual.Channels[0].Inverted,OtherSettingsUnchanged=same}));Close();return;}
            int activateTest=Array.IndexOf(args,"--arb-editor-activate-test");if(activateTest>=0){await TestEditorActivation(args[activateTest+1]);Close();return;}
            int editorTest=Array.IndexOf(args,"--editor-read-test");if(editorTest>=0){tabs.SelectedIndex=2;var before=await client.RefreshAsync(false);await waveEditor.ReadSlotForTest(0);var after=await client.RefreshAsync(false);bool same=before.Channels.SequenceEqual(after.Channels)&&before.Output==after.Output&&before.SelectedChannel==after.SelectedChannel&&before.Trace==after.Trace&&before.Power==after.Power&&before.Phase==after.Phase;bool match=client.GetArbitraryWaveform(0)?.Samples.SequenceEqual(waveEditor.Document.Raw())==true;File.WriteAllText(args[editorTest+1],JsonSerializer.Serialize(new{Passed=same&&match,SettingsUnchanged=same,EditorMatchesDevice=match,SampleCount=waveEditor.Document.Values.Count}));Close();return;}
            int sweepTest=Array.IndexOf(args,"--sweep-live-test");if(sweepTest>=0){await SweepLiveTest(args[sweepTest+1]);Close();return;}
            int reliability=Array.IndexOf(args,"--arb-reliability-test");if(reliability>=0&&reliability+1<args.Length)await RunArbReliabilityTest(args[reliability+1]);
            int arb=Array.IndexOf(args,"--arb-read-test");if(arb>=0&&arb+1<args.Length){int slotArg=Array.IndexOf(args,"--arb-slot");await RunArbitraryReadTest(args[arb+1],slotArg>=0?int.Parse(args[slotArg+1]):0);}
            int live=Array.IndexOf(args,"--live-ui-test");if(live>=0&&live+1<args.Length)await RunLiveTests(args[live+1]);
            int test=Array.IndexOf(args,"--ui-test");if(test>=0&&test+1<args.Length){await RunUiTests(args[test+1]);Close();return;}
            int ready=Array.IndexOf(args,"--ready-file");if(ready>=0&&ready+1<args.Length)File.WriteAllText(args[ready+1],JsonSerializer.Serialize(new{Connected=client.Connected,Identity=state?.Identity,Port=ports.Text}));
            int r=Array.IndexOf(args,"--render");if(r>=0&&r+1<args.Length){await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();var bitmap=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(this);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(args[r+1]))encoder.Save(stream);Close();}
        };
    }
    void Notify(string text){status.Text=text;status.ToolTip=text;}
    void ScanPorts(){if(client.Connected)return;var old=ports.Text;var names=DeviceClient.Ports();ports.ItemsSource=names;ports.SelectedItem=names.Contains(old)?old:names.FirstOrDefault(p=>p=="COM4")??names.FirstOrDefault();}
    async Task Connect(string? forced=null)
    {
        if(Busy)return;
        if(client.Connected){client.Dispose();waveformLoads.Clear();state=null;phaseDirty=false;phaseTimer.Stop();connection.Text="● BAĞLI DEĞİL";connection.Foreground=Brushes.SandyBrown;connect.Content="Bağlan";UpdateEnabled();Notify("Bağlantı kesildi; cihaz çıkışlarının durumu korunuyor.");return;}
        var name=forced??ports.Text;if(string.IsNullOrWhiteSpace(name)){Notify("Bir COM portu seçin.");return;}
        waveformLoads.Clear();await Run(async()=>{Show(await client.ConnectAsync(name),true);Notify(name+" bağlı. Rakam yazarak veya tekerlekle anlık kontrol edebilirsiniz.");});
    }
    async Task<T> Execute<T>(Func<Task<T>> work)
    {
        outstanding++;UpdateEnabled();await operations.WaitAsync();
        try{return await work();}
        catch(Exception ex){Notify("Gönderim hatası: "+ex.Message);if(client.Connected){try{Show(await client.RefreshAsync(false));}catch{client.Dispose();state=null;connection.Text="● BAĞLANTI KESİLDİ";connection.Foreground=Brushes.SandyBrown;connect.Content="Bağlan";}}throw;}
        finally{operations.Release();outstanding--;UpdateEnabled();}
    }
    async Task Run(Func<Task> work){if(closing)return;try{await Execute(async()=>{await work();return true;});}catch(Exception ex){Notify("İşlem tamamlanamadı: "+ex.Message);}}
    void Show(DeviceState s,bool force=false)
    {
        state=s;xyPanel.SyncOutput(s.Output);for(int i=0;i<2;i++)channels[i].Sync(s.Channels[i],i==0?0:s.Phase,force);
        if(!phaseDirty||force){loadingPhase=true;phase.Text=s.Phase.ToString();loadingPhase=false;}UpdatePhasePresets();
        var modelEnd=s.Identity.IndexOf('A');var model=modelEnd>=0?s.Identity[..(modelEnd+1)]:s.Identity;var serial=modelEnd>=0&&modelEnd+1<s.Identity.Length?s.Identity[(modelEnd+1)..]:"—";connection.Text="● BAĞLI";deviceInfo.Text=$"{ports.Text} · Model: {model} · Seri No: {serial}";deviceInfo.ToolTip="Cihaz Kimliği: "+s.Identity;connection.Foreground=Brushes.Turquoise;connect.Content="Bağlantıyı Kes";
        if(!switching.Contains(output))((StatusSwitch)output).SetState(s.Output);if(!switching.Contains(trace))((StatusSwitch)trace).SetState(s.Trace);if(!switching.Contains(power))((StatusSwitch)power).SetState(s.Power);if(!switching.Contains(selected))((ChannelSwitch)selected).SetState(s.SelectedChannel);UpdateComparison();QueueArbitraryLoads();
    }
    void QueueArbitraryLoads(bool force=false)
    {
        if(!client.Connected||state is null||closing)return;
        foreach(int slot in state.Channels.Where(c=>c.Wave>=100).Select(c=>c.Wave-100).Distinct()){
            if(!force&&client.GetArbitraryWaveform(slot)?.IsComplete==true)continue;
            if(waveformLoads.TryGetValue(slot,out var active)&&!active.IsCompleted)continue;
            waveformLoads[slot]=LoadArbitrary(slot,force);
        }
    }
    async Task LoadArbitrary(int slot,bool force)
    {
        try{await client.ReadArbitraryAsync(slot,force);}
        catch(OperationCanceledException){}
        catch(Exception ex){if(!closing&&client.Connected)Notify($"Arb {slot} okunamadı; bağlantı açık: {ex.Message}");}
    }
    void UpdateEnabled()
    {
        bool connected=client.Connected&&!closing;
        sweepPanel?.SetConnected(connected);waveEditor?.SetConnected(connected);xyPanel?.SetConnected(connected);
        foreach(var c in channels)c.SetEnabled(connected);
        global.IsEnabled=connected;power.IsEnabled=connected&&state?.Power.HasValue==true;phase.IsEnabled=connected;
        connect.IsEnabled=!closing;connectionSettings.IsEnabled=!connected&&!Busy;refresh.IsEnabled=connected;
        if(!connected)deviceInfo.Text=$"{ports.Text} · Bağlı değil · Seri No: —";
    }
    async Task Switch(Button button,string command,bool? current)
    {
        if(!current.HasValue||switching.Contains(button))return;
        switching.Add(button);((StatusSwitch)button).SetState(!current.Value);try{await SendGlobal(command+(current.Value?0:1));}finally{switching.Remove(button);((StatusSwitch)button).SetState(command switch{":s1b"=>state?.Output,":s3b"=>state?.Trace,_=>state?.Power});}
    }
    async Task SelectChannel(int target)
    {
        if(switching.Contains(selected))return;
        if(state?.SelectedChannel==target){((ChannelSwitch)selected).SetState(target);return;}
        switching.Add(selected);((ChannelSwitch)selected).SetState(target);
        try{await SendGlobal(":s2b"+target);}finally{switching.Remove(selected);((ChannelSwitch)selected).SetState(state?.SelectedChannel??1);}
    }
    void UpdateComparison()
    {
        if(updatingComparison||channels.Count!=2)return;
        updatingComparison=true;
        try{var first=channels[0].Read();var second=channels[1].Read();double p=int.TryParse(phase.Text,out var value)?value:state?.Phase??0;foreach(var c in channels)c.Compare(first,second,p,comparing);}catch{}finally{updatingComparison=false;}
    }
    async Task SetFlag(string cmd,bool? current){if(current.HasValue)await SendGlobal(cmd+(current.Value?0:1));}
    async Task SendGlobal(string cmd)=>await Run(async()=>{var s=await client.SetGlobalAsync(cmd);Show(s);var expected=cmd[^1]=='1';bool? actual=cmd[..4] switch {":s1b"=>s.Output,":s3b"=>s.Trace,":s9b"=>s.Power,_=>null};if(actual.HasValue&&actual!=expected)throw new IOException("Durum doğrulanamadı.");if(cmd.StartsWith(":s2b")&&s.SelectedChannel!=int.Parse(cmd[4..]))throw new IOException("Kanal seçimi doğrulanamadı.");Notify("Cihaz durumu doğrulandı.");});
    void SelectPhasePreset(int degrees)
    {
        phase.Focus();var text=degrees.ToString();if(phase.Text==text){UpdatePhasePresets();UpdateComparison();return;}
        phase.Text=text;phaseTimer.Stop();if(client.Connected){phaseTimer.Interval=TimeSpan.FromMilliseconds(1);phaseTimer.Start();}
    }
    void UpdatePhasePresets()
    {
        int value=int.TryParse(phase.Text,out var p)?p:-1;
        foreach(var pair in phasePresets){bool active=pair.Key==value;if(Equals(pair.Value.Tag,active))continue;pair.Value.Tag=active;pair.Value.Background=Ui.Brush(active?"#66528D":"#26374D");}
    }
    void PhaseChanged(bool immediate){if(loadingPhase)return;UpdatePhasePresets();UpdateComparison();phaseDirty=true;phaseRevision++;UpdateEnabled();phaseTimer.Stop();if(client.Connected){phaseTimer.Interval=TimeSpan.FromMilliseconds(immediate?1:50);phaseTimer.Start();}}
    async Task FlushPhase(){if(phaseSending||!phaseDirty||!client.Connected)return;phaseSending=true;try{while(phaseDirty&&client.Connected){if(!int.TryParse(phase.Text,out int p)||p<0||p>360){phaseDirty=false;Notify("Faz 0–360 arasında olmalı.");break;}long sent=phaseRevision;try{var actual=await Execute(()=>client.SetGlobalAsync(":s1p"+p));if(actual.Phase!=p)throw new IOException("Faz doğrulanamadı.");if(sent==phaseRevision)phaseDirty=false;Show(actual);Notify("Faz cihazdan doğrulandı.");}catch(Exception ex){phaseDirty=false;Notify(ex.Message);break;}}}finally{phaseSending=false;UpdateEnabled();}}
    void ShowLog()
    {
        logOpen=!logOpen;LogSidebar.Visibility=logOpen?Visibility.Visible:Visibility.Collapsed;
        if(logOpen){UpdateLog();logTimer.Start();}else logTimer.Stop();
    }
    void ClearLog(object sender,RoutedEventArgs e){lock(logLock){recentLog.Clear();logVersion++;}log.Clear();UpdateLog();}
    void CloseLog(object sender,RoutedEventArgs e){if(logOpen)ShowLog();}
    void UpdateLog()
    {
        if(!logOpen)return;
        string text;lock(logLock){if(displayedLogVersion==logVersion)return;displayedLogVersion=logVersion;text=string.Join(Environment.NewLine,recentLog);}
        log.Text=text;log.ScrollToEnd();
    }
    async Task RunArbReliabilityTest(string path)
    {
        DeviceState? before=null;bool selectionWorks=false,restored=false;double firstMs=0,controlMs=0,selectionMs=0,cacheMs=0,connectMs=0;string? error=null;
        var first=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var progressWatch=new System.Diagnostics.Stopwatch();
        void Observe(){if(client.GetArbitraryWaveform(0)?.ReceivedSamples>=128&&first.TrySetResult())firstMs=progressWatch.Elapsed.TotalMilliseconds;}
        client.ArbitraryLoaded+=Observe;
        try{
            var watch=System.Diagnostics.Stopwatch.StartNew();before=await Execute(()=>client.ConnectAsync("COM4"));connectMs=watch.Elapsed.TotalMilliseconds;
            progressWatch.Start();Show(before,true);var transfer=client.ReadArbitraryAsync(0);await first.Task.WaitAsync(TimeSpan.FromSeconds(4));
            watch.Restart();Show(await Execute(()=>client.SetGlobalAsync(":s1p"+before.Phase)));controlMs=watch.Elapsed.TotalMilliseconds;
            int ch=Array.FindIndex(before.Channels,c=>c.Wave==100)+1;if(ch==0)ch=2;
            await Execute(()=>client.ApplyAsync(ch,before.Channels[ch-1] with{Wave=1}));
            watch.Restart();var selectedState=await Execute(()=>client.ApplyAsync(ch,before.Channels[ch-1] with{Wave=100}));selectionMs=watch.Elapsed.TotalMilliseconds;Show(selectedState);selectionWorks=client.Connected&&selectedState.Channels[ch-1].Wave==100;
            await transfer;watch.Restart();var cached=await client.ReadArbitraryAsync(0);cacheMs=watch.Elapsed.TotalMilliseconds;if(!cached.IsComplete)throw new Exception("Arb aktarımı tamamlanmadı.");
        }catch(Exception ex){error=ex.ToString();}
        finally{
            client.ArbitraryLoaded-=Observe;
            if(before is not null&&client.Connected){try{for(int ch=1;ch<=2;ch++)await Execute(()=>client.ApplyAsync(ch,before.Channels[ch-1]));var after=await Execute(()=>client.RefreshAsync(false));Show(after,true);restored=before.Channels.SequenceEqual(after.Channels)&&before.Output==after.Output&&before.SelectedChannel==after.SelectedChannel&&before.Trace==after.Trace&&before.Power==after.Power&&before.Phase==after.Phase;}catch(Exception ex){error+=" Restore: "+ex.Message;}}
            File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=selectionWorks&&restored&&error is null,ConnectMilliseconds=connectMs,FirstSamplesMilliseconds=firstMs,ControlDuringReadMilliseconds=controlMs,ArbSelectionMilliseconds=selectionMs,CachedReadMilliseconds=cacheMs,ArbSelectionConnected=selectionWorks,SettingsRestored=restored,Error=error},new JsonSerializerOptions{WriteIndented=true}));
        }
    }
    async Task RunArbitraryReadTest(string path,int slot=0)
    {
        var before=await Execute(()=>client.RefreshAsync(false));
        var watch=System.Diagnostics.Stopwatch.StartNew();var wave=await client.ReadArbitraryAsync(slot);watch.Stop();
        var after=await Execute(()=>client.RefreshAsync(false));Show(after,true);
        bool unchanged=before.Identity==after.Identity&&before.Channels.SequenceEqual(after.Channels)&&before.Output==after.Output&&before.SelectedChannel==after.SelectedChannel&&before.Trace==after.Trace&&before.Power==after.Power&&before.Phase==after.Phase;
        File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=wave.Count==2048&&unchanged,Slot=wave.Slot,SampleCount=wave.Count,Complete=wave.IsComplete,Empty=wave.IsErased,Minimum=wave.Minimum,Maximum=wave.Maximum,ReadMilliseconds=watch.Elapsed.TotalMilliseconds,SettingsUnchanged=unchanged,Channels=after.Channels},new JsonSerializerOptions{WriteIndented=true}));
        Notify(wave.IsErased?$"Arb {wave.Slot}: boş yuva (0xFFFF); çıkış ayarları korunuyor.":$"Arb {wave.Slot}: {wave.Count} örnek cihazdan okundu. Çıkış ayarları korunuyor.");
    }
    async Task RunLiveTests(string path)
    {
        var checks=new List<string>();DeviceState? baseline=null;
        try{
            baseline=await Execute(()=>client.RefreshAsync());Show(baseline,true);
            if(connectionSettings.IsEnabled||scan.IsEnabled||ports.IsEnabled)throw new Exception("Bağlantı ayarları kilitli değil.");checks.Add("Bağlıyken port tarama, port seçimi kilitli");
            var f=baseline.Channels[0].Frequency;
            channels[0].TestEdit("frequency",(f+.01).ToString(System.Globalization.CultureInfo.InvariantCulture));await channels[0].TestFlush();
            var actual=await Execute(()=>client.RefreshAsync());if(Math.Abs(actual.Channels[0].Frequency-f-.01)>.001)throw new Exception("Doğrudan sayı girişi cihazda doğrulanamadı.");checks.Add("Sayı girişi gerçek cihazda +0,01 Hz ile doğrulandı");
            channels[0].TestWheelAtExponent("frequency",120,0);await channels[0].TestFlush();actual=await Execute(()=>client.RefreshAsync());if(Math.Abs(actual.Channels[0].Frequency-f-1.01)>.001)throw new Exception("Tekerlek cihazda doğrulanamadı.");checks.Add("Fare tekerleği gerçek cihazda +1 Hz ile doğrulandı");
        }catch(Exception ex){checks.Add("HATA: "+ex.Message);}
        finally{
            if(baseline is not null){channels[0].TestEdit("frequency",baseline.Channels[0].Frequency.ToString(System.Globalization.CultureInfo.InvariantCulture));await channels[0].TestFlush();var end=await Execute(()=>client.RefreshAsync());Show(end,true);if(!end.Channels.SequenceEqual(baseline.Channels)||end.Output!=baseline.Output||end.SelectedChannel!=baseline.SelectedChannel||end.Trace!=baseline.Trace||end.Power!=baseline.Power||end.Phase!=baseline.Phase)checks.Add("HATA: başlangıç durumu geri yüklenemedi.");else checks.Add("Tüm cihaz ayarları başlangıç durumuna geri döndü");}
            File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=!checks.Any(x=>x.StartsWith("HATA:")),Tests=checks},new JsonSerializerOptions{WriteIndented=true}));
        }
    }
    async Task RunUiTests(string path)
    {
        var passed=new List<string>();
        try{await UiIntegrationTests.Run(passed);await SweepIntegrationTests.Run(passed);await WaveEditorTests.Run(passed);WaveMathTests.Run(passed);await InteractionTests.Run(passed);await ArbPolarityTests.Run(passed);await XYTests.Run(passed);await XYImportTests.Run(passed,path+".fixture.png");
            var tabSet=Root.Children.OfType<TabControl>().Single();if(tabSet.Items.Count!=4||tabSet.Items.OfType<TabItem>().Any(t=>t.Header.ToString()!.Contains("Ölçüm")))throw new Exception("Ölçüm sekmesi kaldırılmadı.");passed.Add("Dört sekme var; Ölçüm yok, Dalga Editörü ve XY Çizim yerinde");
            if(global.Parent is not Grid container||container.Parent is not TabItem firstTab||!firstTab.Header.ToString()!.Contains("Sinyal"))throw new Exception("Ortak anahtarlar ilk sekmede değil.");passed.Add("Çıkış/Takip/Power Out yalnızca Sinyal Kontrolü sekmesinde");
            var phaseRow=VisualTreeHelper.GetParent(phase) as UIElement;var selectionRow=phaseRow is null?null:VisualTreeHelper.GetParent(phaseRow) as UIElement;if(selectionRow is null||!global.Children.Contains(selectionRow))throw new Exception("Faz kanal seçiminin yanında değil.");passed.Add("Faz kanal seçiminin yanında");foreach(var degrees in new[]{0,90,180,270}){SelectPhasePreset(degrees);if(phase.Text!=degrees.ToString()||!Equals(phasePresets[degrees].Tag,true))throw new Exception("Hazır faz seçimi çalışmadı.");}passed.Add("0/90/180/270 derece hazır seçimleri");
            phase.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice,0,null,phase){RoutedEvent=Keyboard.GotKeyboardFocusEvent});if(channels.Any(c=>!c.PreviewElement.Overlay))throw new Exception("Faz odağı iki grafikte karşılaştırma açmadı.");passed.Add("Faz odağında iki grafik CH1 ve CH2 gösteriyor");
            phase.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice,0,phase,null){RoutedEvent=Keyboard.LostKeyboardFocusEvent});if(channels.Any(c=>c.PreviewElement.Overlay))throw new Exception("Faz odağı bitince karşılaştırma kapanmadı.");passed.Add("Fazdan çıkınca her grafik kendi kanalına dönüyor");
            int windows=Application.Current.Windows.Count;ShowLog();if(!logOpen||LogSidebar.Visibility!=Visibility.Visible||Application.Current.Windows.Count!=windows)throw new Exception("Günlük yan panelde açılmadı.");passed.Add("Günlük yeni pencere açmadan sağ yan panelde görünüyor");ShowLog();if(logOpen||LogSidebar.Visibility!=Visibility.Collapsed)throw new Exception("Günlük yan paneli kapanmadı.");passed.Add("Günlük kapatılınca yan alan geri kazanılıyor");
            await LocalizationTests.Run(this,passed);
            File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=true,Tests=passed},new JsonSerializerOptions{WriteIndented=true}));}
        catch(Exception ex){File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=false,Tests=passed,Error=ex.ToString()},new JsonSerializerOptions{WriteIndented=true}));}
    }
}
public static class Ui
{
    public static SolidColorBrush Brush(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    public static TextBlock Text(string text,int size=14,string color="#E8EEF8")=>new(){Text=text,FontSize=size,Foreground=Brush(color),VerticalAlignment=VerticalAlignment.Center};
    public static Button Button(string text,Action action){var b=new Button{Content=text};b.Click+=(_,_)=>action();return b;}
    public static Button Button(string text,Func<Task> action){var b=new Button{Content=text};b.Click+=async(_,_)=>{try{await action();}catch(Exception ex){Localization.Show(ex.Message,"MHS Studio");}};return b;}
}











































