using System.IO;
namespace MHS5200A.Studio;
public static class ArbitraryWriteProtocol
{
    public static string Command(int slot,int part,IReadOnlyList<int> data){if(slot is <0 or >15||part is <0 or >15||data.Count!=128||data.Any(v=>v is <0 or >4095))throw new ArgumentException("Arb yazma parçası geçersiz.");return $":a{slot:X}{part:X}"+string.Join(',',data);}
}
public sealed partial class DeviceClient
{
    readonly HashSet<int> writingSlots=[];
    public async Task<ArbitraryWaveform> WriteArbitraryAsync(int slot,IEnumerable<int> samples,IProgress<int>? progress=null)
    {
        if(slot is <0 or >15)throw new ArgumentOutOfRangeException(nameof(slot));var data=samples.ToArray();if(data.Length!=2048||data.Any(v=>v is <0 or >4095))throw new ArgumentException("2048 adet 0–4095 örnek gerekli.");
        Task<ArbitraryWaveform>? prior;lock(readSync){if(!writingSlots.Add(slot))throw new InvalidOperationException("Bu yuvaya yazılıyor.");prior=activeReads.TryGetValue(slot,out var active)?active.Task:null;}
        try{if(prior is not null){try{await prior;}catch{}}
            return await Run(()=>{
                if(Flag(":r8b"))throw new IOException("Arb yazmadan önce sweep işlemini durdurun.");if(Flag(":rcb"))throw new IOException("Arb yazmadan önce darbe üretimini durdurun.");
                // Replacing a slot which is currently output would change the live waveform.
                if(Flag(":r1b")){for(int ch=1;ch<=2;ch++){string q=$":r{ch}w";if(ArbitraryProtocol.ParseWave(q,Exchange(q))==100+slot)throw new IOException("Seçili yuva çıkışta kullanılıyor. Önce Sinyal Kontrolü’nden Çıkış’ı kapatın.");}}
                bool started=false;try{
                    for(int part=0;part<16;part++){started=true;if(Exchange(ArbitraryWriteProtocol.Command(slot,part,data.Skip(part*128).Take(128).ToArray()),6000)!="ok")throw new IOException("Arb yazma komutu kabul edilmedi.");progress?.Report((part+1)*50/16);}
                    var verified=new int[2048];for(int part=0;part<16;part++){var read=ArbitraryProtocol.ParsePart(slot,part,Exchange(ArbitraryProtocol.ReadCommand(slot,part)));Array.Copy(read,0,verified,part*128,128);progress?.Report(50+(part+1)*50/16);}
                    if(!data.SequenceEqual(verified))throw new IOException("Geri okunan dalga gönderilen veriyle eşleşmedi.");var waveform=new ArbitraryWaveform(slot,verified);arbitrary[slot]=waveform;ArbitraryLoaded?.Invoke();return waveform;
                }catch(Exception ex){if(started){arbitrary.TryRemove(slot,out _);throw new IOException($"Arb {slot:00} yazımı tamamlanamadı; yuva kısmen değişmiş olabilir. Cihazdan tekrar okuyun. "+ex.Message,ex);}throw;}
            });
        }finally{lock(readSync)writingSlots.Remove(slot);}
    }
}

