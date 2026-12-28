using System.Globalization;
using System.IO;
namespace MHS5200A.Studio;
public static class ArbitraryIntegrationTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool condition,string name){if(!condition)throw new Exception(name);passed.Add(name);}
        bool Reject(Action action){try{action();return false;}catch(InvalidDataException){return true;}}
        Check(ArbitraryProtocol.ReadCommand(10,15)==":bAF","Arb okuma komutu büyük hex harfleri kullanıyor");
        Check(ArbitraryProtocol.ParseWave(":r2w",":r2w10")==100,"Gerçek cihazdaki 10 kodu Arb 0 olarak okunuyor");
        Check(ArbitraryProtocol.ParseWave(":r1w",":r1w1F")==115,"Hex Arb 15 seçimi ayrıştırılıyor");
        Check(ArbitraryProtocol.ParseWave(":r1w",":r1w32")==100&&ArbitraryProtocol.ParseWave(":r1w",":r1w115")==115,"Eski ve doğrudan Arb kodları korunuyor");
        var raw=Enumerable.Range(0,2048).Select(i=>i*2).ToArray();
        string Response(int slot,int part)=>ArbitraryProtocol.ReadCommand(slot,part)+string.Join(',',raw.Skip(part*128).Take(128));
        Check(ArbitraryProtocol.ParsePart(0,0,Response(0,0)).SequenceEqual(raw.Take(128)),"128 örneklik Arb parçası doğru ayrıştırılıyor");
        Check(Reject(()=>ArbitraryProtocol.ParsePart(0,1,Response(0,0))),"Yanlış Arb parça başlığı reddediliyor");
        Check(Reject(()=>ArbitraryProtocol.ParsePart(0,0,":b00"+string.Join(',',raw.Take(127)))),"Eksik Arb örnekleri reddediliyor");
        Check(Reject(()=>ArbitraryProtocol.ParsePart(0,0,":b00"+string.Join(',',Enumerable.Repeat(4096,128)))),"12 bit sınırını aşan örnekler reddediliyor");
        Check(Reject(()=>ArbitraryProtocol.ParsePart(0,0,":b00"+string.Join(',',Enumerable.Repeat("abc",128)))),"Sayısal olmayan Arb verisi reddediliyor");
        Check(Reject(()=>new ArbitraryWaveform(0,raw.Take(1024))),"Eksik bir dalga grafiğe kabul edilmiyor");
        var commands=new List<string>();using var client=new DeviceClient(cmd=>{commands.Add(cmd);if(cmd.Length!=4||!cmd.StartsWith(":b"))throw new IOException("Beklenmeyen komut.");int slot=int.Parse(cmd[2..3],NumberStyles.HexNumber);int part=int.Parse(cmd[3..4],NumberStyles.HexNumber);return Response(slot,part);});
        var wave=await client.ReadArbitraryAsync(0);Check(commands.Count==16&&wave.Samples.SequenceEqual(raw),"16 salt okunur komutla 2048 örnek sırayla birleştiriliyor");
        commands.Clear();var cached=await client.ReadArbitraryAsync(0);Check(commands.Count==0&&ReferenceEquals(wave,cached),"Önbellekteki Arb ayar değişiminde yeniden okunmuyor");
        await client.ReadArbitraryAsync(0,true);Check(commands.Count==16,"Yenile Arb verisini cihazdan yeniden okuyor");
        commands.Clear();var other=await client.ReadArbitraryAsync(1);Check(commands.Count==16&&other.Slot==1,"Farklı Arb yuvalarının önbelleği ayrıdır");
        using var broken=new DeviceClient(cmd=>cmd==":b03"?":b03###":Response(0,int.Parse(cmd[3..4],NumberStyles.HexNumber)));
        bool failed=false;try{await broken.ReadArbitraryAsync(0);}catch(InvalidDataException){failed=true;}Check(failed&&broken.GetArbitraryWaveform(0) is null,"Yarım kalan okuma dalga önbelleğine alınmıyor");
        Check(wave.NormalizedAt(0)==-1&&wave.NormalizedAt(.5)==0&&wave.NormalizedAt(1)==-1,"12 bit örnekler merkez 2048 ile normalize edilip periyodik çiziliyor");
        var partial=ArbitraryWaveform.FromParts(0,new Dictionary<int,int[]>{{0,raw.Take(128).ToArray()}});
        Check(!partial.IsComplete&&partial.ReceivedSamples==128&&partial.TryNormalizedAt(0,out _),"İlk 128 örnek tam aktarım beklenmeden çizime açılıyor");
        Check(!partial.TryNormalizedAt(.5,out _),"Henüz okunmayan bölgeler uydurma veri yerine boş bırakılıyor");
        var map=new Dictionary<string,string>{{":r0c","5212A1234567"},{":r1b","1"},{":r2b","1"},{":r3b","0"},{":r9b","0"},{":r1p","180"},{":rab","0"},{":rbb","0"}};
        foreach(int ch in new[]{1,2})foreach(var pair in new[]{("y","1"),("w",ch==1?"01":"10"),("f","100000"),("a","1000"),("o","120"),("d","500")})map[$":r{ch}{pair.Item1}"]=pair.Item2;
        var wire=new List<(string Command,int Timeout)>();bool arbReadyChecked=false;
        using var responsive=new DeviceClient((cmd,timeout)=>{
            lock(wire)wire.Add((cmd,timeout));
            if(cmd.StartsWith(":s")){var key=":r"+cmd[2..4];map[key]=cmd[4..];if(cmd.StartsWith(":s2w")&&cmd[4..]=="100")map[key]="10";return "ok";}
            if(cmd.StartsWith(":b")){Thread.Sleep(15);return Response(0,int.Parse(cmd[3..4],NumberStyles.HexNumber));}
            if(!arbReadyChecked&&cmd==":r2w"&&map[cmd]=="10"&&wire.Any(x=>x.Command==":s2w100")){if(timeout<3500)throw new TimeoutException("Arb geçişi 1,95 saniye sürüyor.");arbReadyChecked=true;}
            return cmd+map[cmd];
        });
        var basic=await responsive.RefreshAsync(false);Check(wire.All(x=>!x.Command.StartsWith(":b")),"Cihaz durumu okuması tam Arb aktarımını beklemiyor");
        int firstSamples=0;responsive.ArbitraryLoaded+=()=>{firstSamples=Math.Max(firstSamples,responsive.GetArbitraryWaveform(0)?.ReceivedSamples??0);};
        var read=responsive.ReadArbitraryAsync(0);var duplicate=responsive.ReadArbitraryAsync(0);Check(ReferenceEquals(read,duplicate),"Aynı Arb için eşzamanlı istekler tek aktarım kullanıyor");
        var control=responsive.SetGlobalAsync(":s1p180");await control;Check(!read.IsCompleted,"Arb okuması sırasında cihaz kontrolü tam aktarım bitmeden çalışıyor");await read;Check(firstSamples==2048,"Parçalı okuma sonunda tüm 2048 örnek tamamlanıyor");
        await responsive.ApplyAsync(2,basic.Channels[1] with{Wave=1});
        await responsive.ApplyAsync(2,basic.Channels[1]);Check(arbReadyChecked,"Arb seçiminde hazır yanıtı 4,5 saniyelik toleransla doğrulanıyor");
        var lateMap=new Dictionary<string,string>{{":r0c","5212A1234567"},{":r1b","1"},{":r2b","1"},{":r3b","1"},{":r9b","0"},{":r1p","270"},{":rab","0"},{":rbb","0"}};
        foreach(int ch in new[]{1,2})foreach(var pair in new[]{("y","1"),("w","01"),("f","82900"),("a","2000"),("o","120"),("d","500")})lateMap[$":r{ch}{pair.Item1}"]=pair.Item2;
        bool loading=false,lateQueryWaited=false;var delayedCommands=new List<string>();
        using var delayedChannel=new DeviceClient((cmd,timeout)=>{
            delayedCommands.Add(cmd);if(cmd.StartsWith(":s")){lateMap[":r"+cmd[2..4]]=cmd[4..];if(cmd==":s1w100"){lateMap[":r1w"]="10";loading=true;}return "ok";}
            if(loading&&cmd==":r2y"){if(timeout<4000)throw new TimeoutException("CH1 yüklemesi CH2 sorgusunu 2 saniye geciktirdi.");lateQueryWaited=true;loading=false;}
            return cmd+lateMap[cmd];
        });
        var initialLate=await delayedChannel.RefreshAsync(false);var selectedLate=await delayedChannel.ApplyAsync(1,initialLate.Channels[0] with{Wave=100});
        Check(lateQueryWaited&&selectedLate.Channels[0].Wave==100&&delayedChannel.Connected,"CH1 Arb onayı erken gelse bile daha sonraki CH2 sorgusu yükleme toleransıyla bekleniyor");
        Check(selectedLate.Channels[1]==initialLate.Channels[1]&&selectedLate.Output==initialLate.Output&&selectedLate.Trace==initialLate.Trace&&selectedLate.Phase==initialLate.Phase,"Editör Arb seçiminde diğer kanal, çıkış, takip ve faz korunuyor");
        Check(delayedCommands.Where(c=>c.StartsWith(":s")).SequenceEqual(new[]{":s1w100"}),"CH1 Arb seçimi için yalnızca dalga türü yazılıyor");
        var emptyPart=ArbitraryProtocol.ParsePart(1,0,":b10"+string.Join(',',Enumerable.Repeat("q535",128)));
        Check(emptyPart.All(v=>v==ushort.MaxValue),"Cihazın q535 cevabı boş EEPROM sözcüğü olarak ayrıştırılıyor");
        var empty=new ArbitraryWaveform(1,Enumerable.Repeat(ushort.MaxValue,2048).Select(v=>(int)v));
        Check(empty.IsComplete&&empty.IsErased&&!empty.TryNormalizedAt(.25,out _),"Boş yuva okunuyor fakat sahte dalga olarak çizilmiyor");
        var mixed=new ArbitraryWaveform(1,raw.Take(1024).Concat(Enumerable.Repeat((int)ushort.MaxValue,1024)));
        Check(!mixed.IsErased&&mixed.HasErasedSamples&&mixed.TryNormalizedAt(.25,out _)&&!mixed.TryNormalizedAt(.75,out _),"Kısmen boş yuvada yalnızca geçerli örnekler çiziliyor");
        using var allSlots=new DeviceClient(cmd=>{int slot=int.Parse(cmd[2..3],NumberStyles.HexNumber);return cmd+string.Join(',',Enumerable.Repeat(slot==0?"2048":"q535",128));});
        bool allRead=true;for(int slot=0;slot<16;slot++){var data=await allSlots.ReadArbitraryAsync(slot);allRead&=data.Slot==slot&&data.IsComplete&&data.IsErased==(slot!=0);}Check(allRead,"Arb 0–15 yuvaları birbirinden ayrı ve hatasız okunuyor");
        var channel=new ChannelState(100,1000,4,0,50,false,false);
        Check(Math.Abs(WavePreview.Voltage(channel,.00025,0,wave)+1)<.000001,"Arb grafik sinüs yerine okunan gerçek örneği kullanıyor");
        Check(Math.Abs(WavePreview.Voltage(channel,0,90,wave)+1)<.000001,"Faz karşılaştırması gerçek Arb örneklerini kaydırıyor");
        Check(Math.Abs(WavePreview.Voltage(channel with{Inverted=true,Offset=50},.00025,0,wave)-2)<.000001,"Arb grafiğinde genlik, offset ve tersleme uygulanıyor");
    }
}




