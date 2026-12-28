using System.IO;
namespace MHS5200A.Studio;
public static class WaveEditorTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var doc=new WaveDocument();doc.Generate(0);Check(doc.Values.Count==2048&&Math.Abs(doc.Values[512]-1)<1e-9,"Editör 2048 örnekli sinüs oluşturuyor");
        doc.Begin();doc.Stroke(100,-1,200,1);Check(doc.Values[100]==-1&&doc.Values[150]==0&&doc.Values[200]==1,"Fare çizimi atlanan örnekleri doğrusal dolduruyor");doc.Undo();Check(Math.Abs(doc.Values[512]-1)<1e-9&&doc.CanRedo,"Tek çizim hareketi geri alınabiliyor");doc.Redo();Check(doc.Values[100]==-1,"Çizim ileri alınabiliyor");
        doc.Transform(10,2);Check(doc.Values.All(v=>v is >=-1 and <=1),"Editör genlik/offset işlemi 12 bit aralığını koruyor");
        doc.Generate(1);doc.Rotate(90);Check(doc.Values[0]==-1&&doc.Values[512]==1,"Faz kaydırma örnekleri periyodik döndürüyor");doc.Mirror();doc.Invert();Check(doc.Values.Count==2048,"Aynalama ve tersleme örnek sayısını koruyor");
        var raw=Enumerable.Range(0,2048).Select(i=>i*2).ToArray();raw[^1]=4095;doc.LoadRaw(raw);Check(doc.Raw().SequenceEqual(raw),"Cihazın 12 bit verisi kayıpsız düzenleyiciye girip çıkıyor");Check(WaveDocument.ParseFile(doc.ToJson()).SequenceEqual(raw),"Dalga dosyası tam 2048 örnekle kayıpsız açılıp kaydediliyor");Check(WaveDocument.ParseFile(doc.ToCsv()).SequenceEqual(raw),"CSV dosyası kayıpsız açılıp kaydediliyor");
        bool rejected=false;try{WaveDocument.ParseFile("0\n1");}catch(InvalidDataException){rejected=true;}Check(rejected,"Eksik örnekli dosya reddediliyor");rejected=false;try{doc.LoadRaw(Enumerable.Repeat(65535,2048));}catch(InvalidDataException){rejected=true;}Check(rejected,"Boş EEPROM işareti sahte dalgaya dönüştürülmüyor");
        var memory=new Dictionary<string,int[]>();var commands=new List<string>();
        using var fake=new DeviceClient(cmd=>{commands.Add(cmd);if(cmd.StartsWith(":a")){memory[cmd[2..4]]=cmd[4..].Split(',').Select(int.Parse).ToArray();return "ok";}if(cmd.StartsWith(":b"))return cmd+string.Join(',',memory[cmd[2..4]]);return cmd+"0";});
        var written=await fake.WriteArbitraryAsync(15,raw);Check(written.Samples.SequenceEqual(raw)&&fake.GetArbitraryWaveform(15)?.Samples.SequenceEqual(raw)==true,"Arb yazımı 2048 örneği geri okuyarak doğrulayıp önbelleğe alıyor");
        Check(commands.Where(c=>c.StartsWith(":a")).Count()==16&&commands.Any(c=>c.StartsWith(":aFF"))&&commands.Count(c=>c.StartsWith(":b"))==16,"Arb 15 tüm 16 parçayı büyük hex adreslerle yazıp okuyor");Check(commands.All(c=>!c.StartsWith(":s")),"Arb yazımı çıkış, kanal seçimi ve diğer ayarları değiştirmiyor");
        commands.Clear();rejected=false;try{await fake.WriteArbitraryAsync(1,new[]{1,2});}catch(ArgumentException){rejected=true;}Check(rejected&&commands.Count==0,"Geçersiz dalga seri komut göndermeden reddediliyor");
        using var mismatch=new DeviceClient(cmd=>cmd.StartsWith(":a")?"ok":cmd.StartsWith(":b")?cmd+string.Join(',',Enumerable.Repeat(0,128)):cmd+"0");rejected=false;try{await mismatch.WriteArbitraryAsync(1,raw);}catch(IOException){rejected=true;}Check(rejected&&mismatch.GetArbitraryWaveform(1) is null,"Geri okuma farklıysa yazım başarı sayılmıyor ve önbellek temizleniyor");
        commands.Clear();using var active=new DeviceClient(cmd=>{commands.Add(cmd);return cmd+(cmd==":r1b"?"1":cmd==":r1w"?"11":"0");});rejected=false;try{await active.WriteArbitraryAsync(1,raw);}catch(IOException){rejected=true;}Check(rejected&&!commands.Any(c=>c.StartsWith(":a")),"Çıkışta kullanılan Arb yuvasına yazma öncesinde çıkışı kapatma koşulu var");
        using var sweep=new DeviceClient(cmd=>cmd+"1");rejected=false;try{await sweep.WriteArbitraryAsync(1,raw);}catch(IOException){rejected=true;}Check(rejected,"Sweep çalışırken belleğe yazılmıyor");
    }
}
