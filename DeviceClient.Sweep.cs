using System.IO;
namespace MHS5200A.Studio;
public record SweepReading(bool Running,int Channel,double Frequency);
public record SweepState(double Start,double End,int Seconds,int Mode,int Channel,bool Running);
public record PulseSettings(double WidthNs,double PeriodNs,double Amplitude)
{
    public double Frequency=>Math.Round(1e9/PeriodNs,2);
    public double Duty=>WidthNs/PeriodNs*100;
    public void Validate(){if(!double.IsFinite(WidthNs)||!double.IsFinite(PeriodNs)||!double.IsFinite(Amplitude)||WidthNs<40||PeriodNs<=WidthNs||PeriodNs>1e11||Amplitude<0||Amplitude>20)throw new ArgumentException("Darbe: genişlik ≥40 ns, periyot genişlikten büyük ve ≤100 s, genlik 0–20 V.");}
}
public sealed partial class DeviceClient
{
    SweepState? sweepConfiguration;
    SweepState ReadSweep(){bool active=Flag(":r8b");if(active)return sweepConfiguration is not null?sweepConfiguration with{Running=true}:new(Number(":r3f")/100d,Number(":r4f")/100d,0,-1,Number(":r2b"),true);return sweepConfiguration=new(Number(":r3f")/100d,Number(":r4f")/100d,Number(":r1t"),Number(":r7b"),Number(":r2b"),false);}
    public Task<SweepState> ReadSweepAsync()=>Run(ReadSweep);
    public Task<SweepReading> ReadSweepFrequencyAsync(int channel,bool checkStatus=true){if(channel is <1 or >2)throw new ArgumentOutOfRangeException(nameof(channel));return Run(()=>new SweepReading(!checkStatus||Flag(":r8b"),channel,Number($":r{channel}f")/100d));}
    public Task<bool> ReadPulseAsync()=>Run(()=>Flag(":r8b")?false:Flag(":rcb"));
    public static void ValidateSweep(SweepState s){if(!double.IsFinite(s.Start)||!double.IsFinite(s.End)||s.Start<.01||s.End<.01||s.Start>25e6||s.End>25e6||s.Start==s.End||s.Seconds is <1 or >999||s.Mode is <0 or >1||s.Channel is <1 or >2)throw new ArgumentException("Sweep: farklı iki frekans (0,01 Hz–25 MHz), süre 1–999 s.");}
    public Task<SweepState> StartSweepAsync(SweepState s){ValidateSweep(s);return Run(()=>{
        if(Flag(":rcb"))throw new IOException("Önce darbe üretimini durdurun.");
        if(Flag(":r8b"))throw new IOException("Önce sweep işlemini durdurun.");
        Write(Protocol.Frequency(3,s.Start));Write(Protocol.Frequency(4,s.End));Write(":s1t"+s.Seconds);Write(":s7b"+s.Mode);Write(":s2b"+s.Channel);
        var configured=ReadSweep();if(Math.Abs(configured.Start-s.Start)>.011||Math.Abs(configured.End-s.End)>.011||configured.Seconds!=s.Seconds||configured.Mode!=s.Mode||configured.Channel!=s.Channel)throw new IOException("Sweep ayarları doğrulanamadı.");
        Write(":s8b1");if(!Flag(":r8b"))throw new IOException("Sweep başlamadı.");return sweepConfiguration=configured with{Running=true};});}
    public Task<SweepState> StopSweepAsync()=>Run(()=>{Write(":s8b0");var s=ReadSweep();if(s.Running)throw new IOException("Sweep durmadı.");return s;});
    public Task<DeviceState> StartPulseAsync(PulseSettings s){s.Validate();return Run(()=>{
        if(Flag(":r8b"))throw new IOException("Önce sweep işlemini durdurun.");
        // Manufacturer Auto Pulse sequence: CH1 width clock, CH2 repetition clock.
        Write(":s1w1");Write(":s1d999");Write(":s1o200");Write(":s1y1");Write(Protocol.Amplitude(1,s.Amplitude,false));Write(Protocol.Frequency(1,1e9/s.WidthNs));Write(Protocol.Frequency(2,s.Frequency));Write(":scb1");
        if(!Flag(":rcb"))throw new IOException("Darbe modu başlamadı.");return ReadState();});}
    public Task<DeviceState> StopPulseAsync()=>Run(()=>{Write(":scb0");if(Flag(":rcb"))throw new IOException("Darbe modu durmadı.");return ReadState();});
}





