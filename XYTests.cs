using System.IO;
namespace MHS5200A.Studio;
public static class XYTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        for(int shape=0;shape<XYShapes.Names.Length;shape++){var pair=XYShapes.Create(shape);pair.Validate();double jump=Math.Sqrt(Math.Pow(pair.X[^1]-pair.X[0],2)+Math.Pow(pair.Y[^1]-pair.Y[0],2));Check(pair.X.Length==2048&&pair.Y.Length==2048&&pair.RawX.Concat(pair.RawY).All(v=>v is >=0 and <=4095)&&jump<.15,$"XY {XYShapes.Names[shape]}: iki eşit uzunluklu, kapanan 12 bit yol hazır");}
        var heart=XYShapes.Create(0);var mirrored=XYShapes.Create(0,mirrorX:true);Check(heart.X.Zip(mirrored.X).All(p=>Math.Abs(p.First+p.Second)<1e-8)&&heart.Y.Zip(mirrored.Y).All(p=>Math.Abs(p.First-p.Second)<1e-8),"XY aynalama doğru ekseni ters çeviriyor");
        var small=XYShapes.Create(0,size:.45);Check(heart.X.Zip(small.X).All(p=>Math.Abs(p.First/2-p.Second)<1e-8),"XY boyut ayarı X/Y oranını bozmadan ölçekliyor");
        var turned=XYShapes.Create(2,45);Check(turned.X.Concat(turned.Y).All(v=>Math.Abs(v)<=.900001),"Döndürülmüş çizim DAC sınırlarında kalıyor");
        var map=new Dictionary<string,string>{{":r0c","5212A1234567"},{":r1b","1"},{":r2b","2"},{":r3b","1"},{":r9b","0"},{":r1p","270"},{":rab","1"},{":rbb","1"},{":r8b","0"},{":rcb","0"}};
        foreach(int ch in new[]{1,2})foreach(var pair in new[]{("y","0"),("w",ch==1?"10":"11"),("f","82900"),("a","500"),("o","180"),("d","500")})map[$":r{ch}{pair.Item1}"]=pair.Item2;
        var memory=new Dictionary<string,int[]>();var wire=new List<string>();bool failY=false;
        using var device=new DeviceClient(cmd=>{wire.Add(cmd);if(cmd.StartsWith(":a")){if(failY&&cmd.StartsWith(":a15"))return "###";memory[cmd[2..4]]=cmd[4..].Split(',').Select(int.Parse).ToArray();return "ok";}if(cmd.StartsWith(":b"))return cmd+string.Join(',',memory[cmd[2..4]]);if(cmd.StartsWith(":s")){var value=cmd[4..];if(cmd[3]=='w'&&int.Parse(value)>=100)value=(16+int.Parse(value)-100).ToString("X2");map[":r"+cmd[2..4]]=value;return "ok";}return cmd+map[cmd];});
        var configured=await device.PrepareXYAsync(heart,0,1,100,4);
        Check(wire.Contains(":s1w100")&&wire.Contains(":s2w101"),"XY yuvaları zaten seçili olsa bile yeni yazılan veriler iki kanala yeniden yükleniyor");
        Check(configured.Channels[0].Wave==100&&configured.Channels[1].Wave==101,"XY Arb 0→CH1, Arb 1→CH2 eşlemesi doğru");
        Check(configured.Channels.All(c=>c.Frequency==100&&c.Amplitude==4&&c.Offset==0&&c.Inverted==false&&!c.Attenuated)&&configured.Phase==0&&!configured.Trace,"XY iki kanalı ortak hız/genlik, sıfır offset/faz ve normal polariteye ayarlıyor");
        Check(configured.Output&&wire.LastIndexOf(":s1b1")>wire.FindLastIndex(c=>c.StartsWith(":a")||c.StartsWith(":b")||c==":s1p0")&&configured.SelectedChannel==2,"XY çıkışı yazma ve kanal doğrulamasından sonra açıyor; seçili kanal korunuyor");
        Check(device.GetArbitraryWaveform(0)!.Samples.SequenceEqual(heart.RawX)&&device.GetArbitraryWaveform(1)!.Samples.SequenceEqual(heart.RawY)&&wire.Count(c=>c.StartsWith(":a"))==32&&wire.Count(c=>c.StartsWith(":b"))==32,"XY 4096 örneği iki yuvaya yazıp tamamını geri okuyarak doğruluyor");
        Check(wire.IndexOf(":s1b0")<wire.FindIndex(c=>c.StartsWith(":a")),"Bellek yazılmadan önce ortak çıkış kapatılıyor");
        await device.SetGlobalAsync(":s1b1");wire.Clear();var updated=await device.UpdateXYSettingsAsync(0,1,150,2);Check(updated.Output&&updated.Channels.All(c=>c.Frequency==150&&c.Amplitude==2)&&!wire.Any(c=>c.StartsWith(":a")||c.StartsWith(":b")),"XY hız/genlik değişimi belleğe tekrar yazmadan ve çıkışı değiştirmeden uygulanıyor");
        wire.Clear();bool rejected=false;try{await device.PrepareXYAsync(heart,1,1,100,4);}catch(ArgumentException){rejected=true;}Check(rejected&&wire.Count==0,"Aynı XY yuvası komut gönderilmeden reddediliyor");
        map[":r1w"]="12";wire.Clear();rejected=false;try{await device.UpdateXYSettingsAsync(0,1,100,4);}catch(IOException){rejected=true;}Check(rejected&&!wire.Any(c=>c.StartsWith(":s")),"Başka dalga seçilmişse XY hız ayarı o kanalı değiştirmiyor");
        failY=true;wire.Clear();rejected=false;try{await device.PrepareXYAsync(heart,0,1,100,4);}catch(IOException){rejected=true;}Check(rejected&&map[":r1b"]=="0"&&!wire.Contains(":s1b1"),"İkinci yuva yazılamazsa XY başarılı sayılmıyor ve çıkış kapalı kalıyor");
        wire.Clear();map[":r8b"]="1";rejected=false;try{await device.PrepareXYAsync(heart,0,1,100,4);}catch(IOException){rejected=true;}Check(rejected&&!wire.Any(c=>c.StartsWith(":s")||c.StartsWith(":a")),"Aktif sweep sırasında XY hazırlığı cihazı değiştirmiyor");
        map[":r8b"]="0";map[":r1b"]="0";var mainOutput=new StatusSwitch("Çıkış");XYPanel panel=null!;void Show(DeviceState state){mainOutput.SetState(state.Output);panel.SyncOutput(state.Output);}panel=new XYPanel(device,action=>action(),Show,_=>{});panel.SetConnected(true);Show(await device.RefreshAsync(false));wire.Clear();
        await panel.TestToggleOutput();Check(mainOutput.Value==true&&panel.TestOutput==true&&map[":r1b"]=="1","XY çıkış düğmesi açınca ilk sekmenin Çıkış anahtarı da açık oluyor");
        Check(wire.SequenceEqual(new[]{":s1b1",":r1b"}),"XY çıkış düğmesi yalnızca ortak çıkışı değiştirip doğruluyor; Arb belleğine yazmıyor");
        Show(await device.SetGlobalAsync(":s1b0"));Check(mainOutput.Value==false&&panel.TestOutput==false,"İlk sekmeden kapatılan çıkış XY düğmesine yansıyor");
        Show(await device.SetGlobalAsync(":s1b1"));await panel.TestToggleOutput();Check(mainOutput.Value==false&&panel.TestOutput==false&&map[":r1b"]=="0","XY açık çıkışı kapatabiliyor ve iki kontrol senkron kalıyor");
        panel.SetConnected(false);wire.Clear();await panel.TestToggleOutput();Check(!panel.TestOutputEnabled&&panel.TestOutput is null&&wire.Count==0,"Bağlantı yokken XY çıkışı devre dışı ve komut göndermiyor");panel.Stop();
    }
}


