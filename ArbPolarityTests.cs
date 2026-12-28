using System.IO;
namespace MHS5200A.Studio;
public static class ArbPolarityTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var map=new Dictionary<string,string>{{":r0c","5212A1234567"},{":r1b","1"},{":r2b","1"},{":r3b","1"},{":r9b","0"},{":r1p","270"},{":rab","1"},{":rbb","0"}};
        foreach(int ch in new[]{1,2})foreach(var pair in new[]{("y","1"),("w",ch==1?"10":"14"),("f","100000"),("a","2000"),("o","120"),("d","500")})map[$":r{ch}{pair.Item1}"]=pair.Item2;
        var commands=new List<string>();using var fake=new DeviceClient(cmd=>{commands.Add(cmd);if(cmd.StartsWith(":s")){map[":r"+cmd[2..4]]=cmd[4..];return "ok";}return cmd+map[cmd];});
        var before=await fake.RefreshAsync(false);commands.Clear();var actual=await fake.SelectArbitraryAsync(1,0);
        Check(actual.Channels[0].Inverted==false&&actual.Channels[0].Wave==100,"Editörden aynı Arb yuvası seçilirken bile eski CH1 Tersle ayarı kapatılıyor");
        Check(commands.Where(c=>c.StartsWith(":s")).SequenceEqual(new[]{":s1w100",":sab0"}),"Arb seçimi mevcut yuvayı yeniden yüklüyor ve terslemeyi kapatıyor; örneklere ve diğer ayarlara yazmıyor");
        Check(actual.Channels[1]==before.Channels[1]&&actual.Output==before.Output&&actual.Trace==before.Trace&&actual.Phase==before.Phase&&actual.Channels[0].Amplitude==before.Channels[0].Amplitude,"Polarite düzeltmesinde genlik, diğer kanal, çıkış, takip ve faz korunuyor");
        map[":rab"]="1";commands.Clear();var keep=await fake.SelectArbitraryAsync(1,0,false);Check(keep.Channels[0].Inverted==true&&!commands.Any(c=>c.StartsWith(":sab")),"İsteğe bağlı koruma seçeneğiyle kullanıcı bilinçli terslemeyi koruyabiliyor");
        foreach(int channel in new[]{1,2}){
            var delayedMap=new Dictionary<string,string>(map);delayedMap[":rab"]="0";delayedMap[":rbb"]="0";bool pending=false,ackChecked=false,lateChecked=false;var delayedWire=new List<string>();
            using var delayed=new DeviceClient((cmd,timeout)=>{delayedWire.Add(cmd);if(cmd.StartsWith(":s")){if(cmd==$":s{(channel==1?"a":"b")}b1"){if(timeout<4000)throw new TimeoutException("Arb tersleme onayı 2 saniye gecikiyor.");ackChecked=true;pending=true;}delayedMap[":r"+cmd[2..4]]=cmd[4..];return "ok";}if(pending&&cmd==":r2y"){if(timeout<4000)throw new TimeoutException("Tersleme sonrası diğer kanalın yanıtı gecikiyor.");pending=false;lateChecked=true;}return cmd+delayedMap[cmd];});
            var initial=await delayed.RefreshAsync(false);delayedWire.Clear();var inverted=await delayed.ApplyAsync(channel,initial.Channels[channel-1] with{Inverted=true});Check(ackChecked&&lateChecked&&inverted.Channels[channel-1].Inverted==true&&delayed.Connected,$"CH{channel} Arb Tersle geciken komut onayı ve diğer kanal yanıtını bağlantıyı koparmadan bekliyor");Check(delayedWire.Where(c=>c.StartsWith(":s")).SequenceEqual(new[]{$":s{(channel==1?"a":"b")}b1"})&&inverted.Channels[2-channel]==initial.Channels[2-channel]&&inverted.Output==initial.Output&&inverted.Phase==initial.Phase,$"CH{channel} Arb Tersle yalnızca tersleme komutu gönderiyor, diğer ayarları koruyor");
            var restored=await delayed.ApplyAsync(channel,inverted.Channels[channel-1] with{Inverted=false});Check(restored.Channels.SequenceEqual(initial.Channels),$"CH{channel} Arb Tersle geri kapatılabiliyor");
        }
        var doc=new WaveDocument();doc.Replace(Enumerable.Repeat(.5,2048));Check(doc.Raw().All(v=>v==3072),"Pozitif Arb örneği doğru işaretli 12 bit koda dönüştürülüyor");var wave=new ArbitraryWaveform(0,doc.Raw());var normal=new ChannelState(100,1000,4,0,50,false,false);Check(WavePreview.Voltage(normal,0,0,wave)==1&&WavePreview.Voltage(normal with{Inverted=true},0,0,wave)==-1,"Aynı pozitif örnek Tersle kapalıyken +1 V, açıkken −1 V oluyor");
    }
}


