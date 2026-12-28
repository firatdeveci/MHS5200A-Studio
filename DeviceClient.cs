using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Collections.Concurrent;

namespace MHS5200A.Studio;
public record ChannelState(int Wave, double Frequency, double Amplitude, int Offset, double Duty, bool Attenuated, bool? Inverted);
public record DeviceState(string Identity, ChannelState[] Channels, bool Output, int SelectedChannel, bool Trace, bool? Power, int Phase);
public static class Protocol
{
    public static int Parse(string command,string response)
    {
        if(!response.StartsWith(command,StringComparison.Ordinal) || !int.TryParse(response[command.Length..], NumberStyles.None,CultureInfo.InvariantCulture,out var n)) throw new IOException($"Geçersiz yanıt: {command} → {response}");
        return n;
    }
    public static string Frequency(int ch,double hz)=>$":s{ch}f{(long)Math.Round(hz*100,MidpointRounding.AwayFromZero)}";
    public static string Amplitude(int ch,double volts,bool attenuated)=>$":s{ch}a{(int)Math.Round(volts*(attenuated?1000:100),MidpointRounding.AwayFromZero)}";
    public static string Duty(int ch,double percent)=>$":s{ch}d{(int)Math.Round(percent*10,MidpointRounding.AwayFromZero)}";
    public static string GlobalQuery(string command)
    {
        if(command.Length<5||!int.TryParse(command[4..],out var value))throw new ArgumentException("Komut geçersiz.");
        if(command.StartsWith(":s1p")&&value is >=0 and <=360)return ":r1p";
        if(command.StartsWith(":s2b")&&value is 1 or 2)return ":r2b";
        if(value is 0 or 1&&command[..4] is ":s1b" or ":s3b" or ":s9b")return ":r"+command[2..4];
        throw new ArgumentException("Komut geçersiz.");
    }
    public static void Validate(ChannelState s)
    {
        if(!(s.Wave is >=0 and <=4 or >=100 and <=115) || !double.IsFinite(s.Frequency) || s.Frequency<0 || s.Frequency>25_000_000 || !double.IsFinite(s.Amplitude) || s.Amplitude<0 || s.Amplitude>(s.Attenuated?2:20) || s.Offset is < -120 or >120 || !double.IsFinite(s.Duty) || s.Duty<0 || s.Duty>99.9) throw new ArgumentException("Aralıklar: 0–25M Hz, 0–20 Vpp (−20 dB: 0–2 Vpp), offset ±120%, duty 0–99,9%.");
    }
}
public sealed partial class DeviceClient : IDisposable
{
    SerialPort? port;
    long arbTransitionUntil;
    const int ArbTransitionTimeout=6000;
    readonly Func<string,int,string>? testTransport;
    public DeviceClient(){} 
    internal DeviceClient(Func<string,string> transport){testTransport=(cmd,_)=>transport(cmd);}
    internal DeviceClient(Func<string,int,string> transport){testTransport=transport;}
    DeviceState? confirmed;
    readonly ConcurrentDictionary<int,ArbitraryWaveform> arbitrary=[];
    readonly object readSync=new();
    readonly Dictionary<int,SlotRead> activeReads=[];
    CancellationTokenSource lifetime=new();
    sealed class SlotRead {public Task<ArbitraryWaveform>? Task;}
    public event Action<string>? Progress;
    public event Action? ArbitraryLoaded;
    public ArbitraryWaveform? GetArbitraryWaveform(int slot)=>arbitrary.TryGetValue(slot,out var waveform)?waveform:null;
    readonly SemaphoreSlim gate=new(1,1);
    public bool Connected=>testTransport is not null||port?.IsOpen==true;
    public event Action<string>? Log;
    public static string[] Ports()=>SerialPort.GetPortNames().Order().ToArray();
    string Exchange(string cmd,int timeoutMs=1800)
    {
        // Arb selection or inversion can reload DAC memory and delay the ACK or a later query.
        if(Environment.TickCount64<arbTransitionUntil)timeoutMs=Math.Max(timeoutMs,ArbTransitionTimeout);
        if(testTransport is not null)return testTransport(cmd,timeoutMs);
        if(!Connected)throw new IOException("Cihaz bağlantısı yok.");
        var serial=port!;Log?.Invoke("→ "+cmd);serial.Write(cmd+"\n");
        var timer=System.Diagnostics.Stopwatch.StartNew();int oldTimeout=serial.ReadTimeout;
        try{while(timer.ElapsedMilliseconds<timeoutMs){
            serial.ReadTimeout=Math.Max(1,timeoutMs-(int)timer.ElapsedMilliseconds);
            var response=serial.ReadLine().Trim();if(response.Length==0)continue;Log?.Invoke("← "+response);
            bool matches=cmd.StartsWith(":r")||cmd.StartsWith(":b")?response.StartsWith(cmd,StringComparison.Ordinal):response=="ok";
            if(matches||response.Contains("###"))return response;
            Log?.Invoke("Eski/ilgisiz yanıt atlandı: "+response);
        }}finally{if(serial.IsOpen)serial.ReadTimeout=oldTimeout;}
        throw new TimeoutException("Cihaz yanıt vermedi: "+cmd);
    }
    int Number(string cmd)=>Protocol.Parse(cmd,Exchange(cmd));
    bool Flag(string cmd) { var v=Number(cmd); return v switch {0=>false,1=>true,_=>throw new IOException("Geçersiz durum: "+cmd)}; }
    bool? Optional(string cmd) { try{return Flag(cmd);} catch(TimeoutException){return null;} catch(IOException){return null;} }
    void Write(string cmd) { var r=Exchange(cmd); if(r!="ok") throw new IOException($"Komut kabul edilmedi: {cmd} → {r}"); }
    ChannelState ReadChannel(int ch)
    {
        var atten=!Flag($":r{ch}y");
        string query=$":r{ch}w";var wave=ArbitraryProtocol.ParseWave(query,Exchange(query));
        return new(wave,Number($":r{ch}f")/100.0,Number($":r{ch}a")/(atten?1000.0:100.0),Number($":r{ch}o")-120,Number($":r{ch}d")/10.0,atten,Optional(ch==1?":rab":":rbb"));
    }
    DeviceState ReadState()=>ReadStateCore(false);
    DeviceState ReadStateCore(bool reloadArbitrary)
    {
        if(confirmed is not null&&sweepConfiguration?.Running==true&&Flag(":r8b")){var c=(ChannelState[])confirmed.Channels.Clone();for(int i=0;i<2;i++)c[i]=c[i] with{Frequency=Number($":r{i+1}f")/100d};return confirmed=confirmed with{Channels=c,Output=Flag(":r1b"),SelectedChannel=Number(":r2b")};}
        var identity=Exchange(":r0c");
        if(!identity.StartsWith(":r0c52",StringComparison.Ordinal)) throw new IOException("MHS5200 cihaz kimliği doğrulanamadı: "+identity);
        confirmed=new(identity[4..],[ReadChannel(1),ReadChannel(2)],Flag(":r1b"),Number(":r2b"),Flag(":r3b"),Optional(":r9b"),Number(":r1p"));
        return confirmed;
    }
    public async Task<DeviceState> ConnectAsync(string name)
    {
        await gate.WaitAsync();
        try { return await Task.Run(()=>{
            Dispose(); lifetime=new CancellationTokenSource(); port=new SerialPort(name,57600,Parity.None,8,StopBits.One){ReadTimeout=1800,WriteTimeout=1800,NewLine="\n",Encoding=Encoding.ASCII,Handshake=Handshake.None};
            try{port.Open();return ReadState();}catch{Dispose();throw;}
        }); } finally {gate.Release();}
    }
    public async Task<DeviceState> RefreshAsync(bool reloadArbitrary=true)=>await Run(()=>ReadStateCore(reloadArbitrary));
    public Task<ArbitraryWaveform> ReadArbitraryAsync(int slot,bool force=false)
    {
        if(slot is <0 or >15)throw new ArgumentOutOfRangeException(nameof(slot));
        lock(readSync){
            if(writingSlots.Contains(slot))throw new InvalidOperationException("Bu yuvaya yazılıyor; tamamlanmasını bekleyin.");
            if(!force&&arbitrary.TryGetValue(slot,out var cached)&&cached.IsComplete)return Task.FromResult(cached);
            if(activeReads.TryGetValue(slot,out var running)&&running.Task is {IsCompleted:false})return running.Task;
            var entry=new SlotRead();activeReads[slot]=entry;return entry.Task=ReadArbitraryParts(slot,entry,lifetime.Token);
        }
    }
    async Task<ArbitraryWaveform> ReadArbitraryParts(int slot,SlotRead entry,CancellationToken cancellation)
    {
        var parts=new Dictionary<int,int[]>();
        try{
            // Spread early samples over the period; unknown sections remain gaps in the preview.
            foreach(int part in new[]{0,8,4,12,2,10,6,14,1,9,5,13,3,11,7,15}){
                cancellation.ThrowIfCancellationRequested();
                var values=await Run(()=>{cancellation.ThrowIfCancellationRequested();if(sweepConfiguration?.Running==true)throw new OperationCanceledException("Sweep sırasında Arb okuması ertelendi.");return ArbitraryProtocol.ParsePart(slot,part,Exchange(ArbitraryProtocol.ReadCommand(slot,part)));});
                cancellation.ThrowIfCancellationRequested();parts[part]=values;var partial=ArbitraryWaveform.FromParts(slot,parts);arbitrary[slot]=partial;
                ArbitraryLoaded?.Invoke();Progress?.Invoke($"Arb {slot}: {partial.ReceivedSamples}/2048 örnek okundu…");
                // Release the serial queue between blocks so output/channel controls can run.
                await Task.Delay(1,cancellation);
            }
            var completed=arbitrary[slot];Progress?.Invoke(completed.IsErased?$"Arb {slot}: boş yuva (2048 × 0xFFFF).":$"Arb {slot}: 2048 örnek hazır.");return completed;
        }catch{if(!cancellation.IsCancellationRequested&&(!arbitrary.TryGetValue(slot,out var cached)||!cached.IsComplete))arbitrary.TryRemove(slot,out _);throw;}
        finally{lock(readSync){if(activeReads.TryGetValue(slot,out var current)&&ReferenceEquals(current,entry))activeReads.Remove(slot);}}
    }
    async Task<T> Run<T>(Func<T> work)
    {
        await gate.WaitAsync();try{return await Task.Run(work);}finally{gate.Release();}
    }
    public async Task<DeviceState> SetGlobalAsync(string command)
    {
        _=Protocol.GlobalQuery(command);
        if(!(command is ":s1b0" or ":s1b1" or ":s2b1" or ":s2b2" or ":s3b0" or ":s3b1" or ":s9b0" or ":s9b1") && !command.StartsWith(":s1p"))throw new ArgumentException("Desteklenmeyen komut.");
        return await Run(()=>{
            if(sweepConfiguration?.Running==true&&!command.StartsWith(":s1b")&&Flag(":r8b"))throw new IOException("Bu ayar için önce sweep işlemini durdurun.");
            var current=confirmed??ReadState();Write(command);
            var query=Protocol.GlobalQuery(command);var actual=Number(query);var expected=int.Parse(command[4..],CultureInfo.InvariantCulture);
            if(actual!=expected)throw new IOException($"Durum doğrulanamadı: {query} → {actual}, beklenen {expected}");
            confirmed=command[..4] switch {":s1b"=>current with{Output=actual==1},":s2b"=>current with{SelectedChannel=actual},":s3b"=>current with{Trace=actual==1},":s9b"=>current with{Power=actual==1},":s1p"=>current with{Phase=actual},_=>throw new ArgumentException("Komut geçersiz.")};return confirmed;
        });
    }
    public async Task<DeviceState> ApplyAsync(int channel,ChannelState target,bool forceWaveReload=false)
    {
        if(channel is <1 or >2)throw new ArgumentException("Kanal geçersiz.");Protocol.Validate(target);
        return await Run(()=>{
            if(sweepConfiguration?.Running==true&&Flag(":r8b"))throw new IOException("Kanal ayarlarını değiştirmeden önce sweep işlemini durdurun.");
            var selectedBefore=Number(":r2b");
            var current=ReadChannel(channel);
            try {
            // Only write changed values. Attenuation is changed before the final amplitude value.
            if(current.Attenuated!=target.Attenuated)Write($":s{channel}y{(target.Attenuated?0:1)}");
            if(current.Amplitude!=target.Amplitude || current.Attenuated!=target.Attenuated)Write(Protocol.Amplitude(channel,target.Amplitude,target.Attenuated));
            if(current.Frequency!=target.Frequency)Write(Protocol.Frequency(channel,target.Frequency));
            if(current.Wave!=target.Wave||(forceWaveReload&&target.Wave>=100)){if(target.Wave>=100)arbTransitionUntil=Environment.TickCount64+ArbTransitionTimeout;Write($":s{channel}w{target.Wave}");if(target.Wave>=100)arbTransitionUntil=Environment.TickCount64+ArbTransitionTimeout;string waveQuery=$":r{channel}w";var readWave=ArbitraryProtocol.ParseWave(waveQuery,Exchange(waveQuery,target.Wave>=100?4500:1800));if(readWave!=target.Wave)throw new IOException("Dalga seçimi doğrulanamadı.");}
            if(current.Duty!=target.Duty)Write(Protocol.Duty(channel,target.Duty));
            if(current.Offset!=target.Offset)Write($":s{channel}o{target.Offset+120}");
            if(target.Inverted is bool invert && current.Inverted!=invert) {
                if(current.Inverted is null)throw new IOException("Bu cihazda tersleme durumu okunamadı.");
                bool reloadsArb=current.Wave>=100||target.Wave>=100;
                if(reloadsArb)arbTransitionUntil=Environment.TickCount64+ArbTransitionTimeout;
                Write($":s{(channel==1?"a":"b")}b{(invert?1:0)}");
                if(reloadsArb)arbTransitionUntil=Environment.TickCount64+ArbTransitionTimeout;
            }
            } finally { if(Number(":r2b")!=selectedBefore)Write(":s2b"+selectedBefore); }
            var actual=ReadState();arbTransitionUntil=0;var c=actual.Channels[channel-1];
            if(Math.Abs(c.Frequency-target.Frequency)>.011 || Math.Abs(c.Amplitude-target.Amplitude)>.011 || c.Wave!=target.Wave || Math.Abs(c.Duty-target.Duty)>.11 || c.Offset!=target.Offset || c.Attenuated!=target.Attenuated || (target.Inverted.HasValue && c.Inverted!=target.Inverted))throw new IOException("Cihazın geri okunan ayarları istekten farklı. Yenile ile güncel durumu okuyun.");
            return actual;
        });
    }
    public void Dispose(){arbTransitionUntil=0;lifetime.Cancel();port?.Dispose();port=null;confirmed=null;arbitrary.Clear();lock(readSync)activeReads.Clear();}
}















