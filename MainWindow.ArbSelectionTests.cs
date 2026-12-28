using System.IO;
using System.Text.Json;
namespace MHS5200A.Studio;
public partial class MainWindow
{
    async Task TestEditorActivation(string path)
    {
        DeviceState? before=null;var wire=new List<object>();var clock=System.Diagnostics.Stopwatch.StartNew();bool selectedOk=false,restored=false;string? error=null;
        void Trace(string text){lock(wire)wire.Add(new{Ms=clock.Elapsed.TotalMilliseconds,Text=text.Length>180?text[..180]+"…":text});}
        client.Log+=Trace;
        try{before=await client.RefreshAsync(false);await client.ApplyAsync(1,before.Channels[0] with{Wave=1,Inverted=true});await waveEditor.ReadSlotForTest(0);await waveEditor.ActivateForTest();if(!client.Connected)throw new IOException("Editör seçimi sonrası bağlantı kapandı.");var after=await client.RefreshAsync(false);selectedOk=after.Channels[0].Wave==100&&after.Channels[0].Inverted==false;if(!selectedOk)throw new IOException("CH1 Arb 0 seçilemedi.");}
        catch(Exception ex){error=ex.ToString();}
        finally{if(before is not null){try{if(!client.Connected)await client.ConnectAsync("COM4");for(int i=1;i<=2;i++)await client.ApplyAsync(i,before.Channels[i-1]);await client.SetGlobalAsync(":s2b"+before.SelectedChannel);var after=await client.RefreshAsync(false);restored=before.Channels.SequenceEqual(after.Channels)&&before.SelectedChannel==after.SelectedChannel&&before.Output==after.Output&&before.Trace==after.Trace&&before.Power==after.Power&&before.Phase==after.Phase;}catch(Exception ex){error+=" Restore: "+ex.Message;}}client.Log-=Trace;File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=selectedOk&&restored&&error is null,Selected=selectedOk,SettingsRestored=restored,Error=error,Wire=wire},new JsonSerializerOptions{WriteIndented=true}));}
    }
}

