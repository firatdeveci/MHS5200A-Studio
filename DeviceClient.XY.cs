using System.IO;
namespace MHS5200A.Studio;
public sealed record XYProgress(string Stage,int Percent);
public sealed partial class DeviceClient
{
    public static void ValidateXY(int slotX,int slotY,double frequency,double amplitude){if(slotX is <0 or >15||slotY is <0 or >15||slotX==slotY||!double.IsFinite(frequency)||frequency<.1||frequency>1000||!double.IsFinite(amplitude)||amplitude<0||amplitude>20)throw new ArgumentException("Farklı iki Arb yuvası seçin. Çizim hızı 0,1–1000 Hz; genlik 0–20 Vpp olmalı.");}
    Task<bool> CheckXYIdle()=>Run(()=>{if(Flag(":r8b"))throw new IOException("XY hazırlamadan önce sweep’i durdurun.");if(Flag(":rcb"))throw new IOException("XY hazırlamadan önce darbe üretimini durdurun.");return true;});
    public async Task<DeviceState> PrepareXYAsync(XYDrawing drawing,int slotX,int slotY,double frequency,double amplitude,IProgress<XYProgress>? progress=null)
    {
        drawing.Validate();ValidateXY(slotX,slotY,frequency,amplitude);var x=drawing.RawX;var y=drawing.RawY;
        await CheckXYIdle();var before=await RefreshAsync(false);if(before.Channels.Any(c=>c.Inverted is null))throw new IOException("XY için iki kanalın tersleme durumu okunabilir olmalı.");
        bool begun=false;
        try{
            await SetGlobalAsync(":s1b0");begun=true;await SetGlobalAsync(":s3b0");progress?.Report(new("Çıkış kapalı · X dalgası yazılıyor",0));
            await WriteArbitraryAsync(slotX,x,new Progress<int>(v=>progress?.Report(new($"CH1 / X · Arb {slotX:00} yazılıyor ve doğrulanıyor",v*40/100))));
            await WriteArbitraryAsync(slotY,y,new Progress<int>(v=>progress?.Report(new($"CH2 / Y · Arb {slotY:00} yazılıyor ve doğrulanıyor",40+v*40/100))));
            progress?.Report(new("Kanallar, ortak hız ve 0° faz ayarlanıyor",82));await ConfigureXYChannels(slotX,slotY,frequency,amplitude,false);
            progress?.Report(new("Doğrulama tamamlandı · Çıkış açılıyor",96));var actual=await SetGlobalAsync(":s1b1");if(!actual.Output)throw new IOException("XY çıkışı açık olarak doğrulanamadı.");progress?.Report(new("XY hazır · Çıkış açık",100));return actual;
        }catch(Exception ex){if(begun){try{await SetGlobalAsync(":s1b0");}catch{}throw new IOException("XY hazırlığı tamamlanamadı; Arb yuvaları kısmen değişmiş olabilir. "+ex.Message,ex);}throw;}
    }
    public async Task<DeviceState> UpdateXYSettingsAsync(int slotX,int slotY,double frequency,double amplitude){ValidateXY(slotX,slotY,frequency,amplitude);await CheckXYIdle();return await ConfigureXYChannels(slotX,slotY,frequency,amplitude,true);}
    async Task<DeviceState> ConfigureXYChannels(int slotX,int slotY,double frequency,double amplitude,bool checkSlots)
    {
        var current=await RefreshAsync(false);if(checkSlots&&(current.Channels[0].Wave!=100+slotX||current.Channels[1].Wave!=100+slotY))throw new IOException("CH1/CH2 üzerinde hazırlanan XY yuvaları seçili değil; çifti yeniden hazırlayın.");
        await SetGlobalAsync(":s3b0");
        await ApplyAsync(1,current.Channels[0] with{Wave=100+slotX,Frequency=frequency,Amplitude=amplitude,Offset=0,Attenuated=false,Inverted=false},forceWaveReload:!checkSlots);
        await ApplyAsync(2,current.Channels[1] with{Wave=100+slotY,Frequency=frequency,Amplitude=amplitude,Offset=0,Attenuated=false,Inverted=false},forceWaveReload:!checkSlots);
        return await SetGlobalAsync(":s1p0");
    }
}

