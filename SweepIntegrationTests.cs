using System.IO;
namespace MHS5200A.Studio;
public static class SweepIntegrationTests
{
    public static async Task Run(List<string> passed){
        void Check(bool v,string n){if(!v)throw new Exception(n);passed.Add(n);}
        Check(OperationPreview.SweepPoint(100,1000,false,550) is {X:0.5,Y:0.5},"Doğrusal sweep noktası frekansın grafik konumuna yerleşiyor");
        var logPoint=OperationPreview.SweepPoint(100,10000,true,1000);Check(logPoint.HasValue&&Math.Abs(logPoint.Value.X-.5)<1e-9,"Logaritmik sweep noktası logaritmik zaman eksenine yerleşiyor");
        Check(OperationPreview.SweepPoint(1000,100,false,1000) is {X:0,Y:1}&&OperationPreview.SweepPoint(1000,100,false,100) is {X:1,Y:0},"Azalan sweep noktası doğru yönde ilerliyor");
        Check(OperationPreview.SweepPoint(100,1000,false,50) is null&&OperationPreview.SweepPoint(0,100,true,50) is null,"Aralık dışı ve geçersiz frekanslar grafikte nokta üretmiyor");
        var data=new Dictionary<string,string>{{":r3f","100000"},{":r4f","1000000"},{":r1t","10"},{":r7b","0"},{":r2b","1"},{":r8b","0"},{":rcb","0"}};var cmds=new List<string>();
        using var d=new DeviceClient(cmd=>{cmds.Add(cmd);if(cmd.StartsWith(":s")){data[":r"+cmd[2..4]]=cmd[4..];return "ok";}return cmd+data[cmd];});
        var s=await d.ReadSweepAsync();Check(!s.Running&&s.Start==1000&&s.End==10000&&s.Seconds==10,"Sweep ayarları protokol ölçeğinde okunuyor");Check(cmds.All(c=>c.StartsWith(":r")),"Sekme yüklemesi yalnızca okuma yapıyor");cmds.Clear();
        s=await d.StartSweepAsync(new(2000,20000,5,1,2,false));Check(s.Running&&s.Mode==1&&s.Channel==2,"Logaritmik sweep CH2 üzerinde başlatılıp doğrulanıyor");Check(cmds.Where(c=>c.StartsWith(":s")).SequenceEqual(new[]{":s3f200000",":s4f2000000",":s1t5",":s7b1",":s2b2",":s8b1"}),"Sweep gerçek firmware için 1 ile başlatılıyor");Check(!cmds.Any(c=>c.StartsWith(":s1b")||c.StartsWith(":s3b")||c.StartsWith(":s9b")),"Sweep ortak çıkış anahtarlarını değiştirmiyor");
        data[":r2f"]="123456";cmds.Clear();var reading=await d.ReadSweepFrequencyAsync(2);Check(reading.Running&&reading.Channel==2&&reading.Frequency==1234.56&&cmds.SequenceEqual(new[]{":r8b",":r2f"}),"Anlık sweep göstergesi yalnızca güvenli durum/frekans sorgularını kullanıyor");
        cmds.Clear();await d.ReadSweepFrequencyAsync(2,false);Check(cmds.SequenceEqual(new[]{":r2f"}),"Hızlı frekans okuması tek seri sorgu kullanıyor");
        cmds.Clear();await d.ReadSweepAsync();await d.ReadPulseAsync();Check(!cmds.Any(c=>c is ":r1t" or ":r7b" or ":rcb"),"Çalışan sweep durduran sorgulardan korunuyor");Check(!(await d.StopSweepAsync()).Running,"Sweep durdurma geri okunarak doğrulanıyor");
        var pulseSamples=PulsePreview.Samples(new(1000,10000,5));Check(pulseSamples[1]==new System.Windows.Point(0,2.5)&&pulseSamples[2]==new System.Windows.Point(1000,2.5)&&pulseSamples[3]==new System.Windows.Point(1000,-2.5)&&pulseSamples[^1]==new System.Windows.Point(30000,-2.5),"Darbe grafiği gerçek genişlik/periyot/genliği zaman-volt noktalarına dönüştürüyor");Check(PulsePreview.Samples(new(2000,10000,10))[2]==new System.Windows.Point(2000,5),"Genişlik ve genlik değişimi grafiğe yansıyor");Check(PulsePreview.Samples(new(1000,20000,0)).All(point=>point.Y==0),"Sıfır genlik düz sıfır volt çizgisi oluşturuyor");
        Check(PulsePreview.Samples(new(1000,10000,20)).All(point=>Math.Abs(point.Y)<=10),"20 Vpp darbe önizlemesi ±10 V tepe sınırında");
        var p=new PulseSettings(1000,10000,5);p.Validate();Check(p.Frequency==100000&&p.Duty==10,"Darbe periyot ve genişliğinden frekans/duty hesaplanıyor");
        bool bad=false;try{new PulseSettings(1000,1000,5).Validate();}catch(ArgumentException){bad=true;}Check(bad,"Geçersiz darbe periyodu reddediliyor");
        bad=false;try{await d.StartSweepAsync(new(1,1,1,0,1,false));}catch(ArgumentException){bad=true;}Check(bad,"Eşit sweep uçları cihazdan önce reddediliyor");
        data[":rcb"]="1";cmds.Clear();bad=false;try{await d.StartSweepAsync(new(1000,2000,1,0,1,false));}catch(IOException){bad=true;}Check(bad&&cmds.All(c=>c.StartsWith(":r")),"Darbe çalışırken sweep komutu gönderilmiyor");
    }
}







