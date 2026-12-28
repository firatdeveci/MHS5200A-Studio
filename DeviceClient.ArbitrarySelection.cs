using System.IO;
namespace MHS5200A.Studio;
public sealed partial class DeviceClient
{
    public async Task<DeviceState> SelectArbitraryAsync(int channel,int slot,bool samePolarity=true)
    {
        if(channel is <1 or >2||slot is <0 or >15)throw new ArgumentOutOfRangeException();
        var current=await RefreshAsync(false);var target=current.Channels[channel-1];
        if(samePolarity&&target.Inverted is null)throw new IOException("Tersleme durumu okunamadığı için çizim polaritesi doğrulanamıyor.");
        return await ApplyAsync(channel,target with{Wave=100+slot,Inverted=samePolarity?false:target.Inverted},forceWaveReload:true);
    }
}

