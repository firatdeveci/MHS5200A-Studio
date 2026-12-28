using System.IO;
using System.Text.Json;
namespace MHS5200A.Studio;
public partial class MainWindow
{
    async Task SweepLiveTest(string path){DeviceState? before=null;SweepState? sweep=null;var samples=new List<double>();var tracker=new SweepTracker();var responseMs=new List<double>();var intervalsMs=new List<double>();var timing=System.Diagnostics.Stopwatch.StartNew();double previous=-1;bool runRead=false,pauseRead=false,restored=false;string? error=null;
        try{before=await client.RefreshAsync(false);sweep=await client.ReadSweepAsync();if(await client.ReadPulseAsync())throw new Exception("Darbe çalışıyor; test yapılmadı.");await client.StopSweepAsync();var actual=await client.StartSweepAsync(sweep);tracker.Begin(actual.Start,actual.End,actual.Mode==1);runRead=actual.Running;for(int i=0;i<100;i++){double began=timing.Elapsed.TotalMilliseconds;if(previous>=0)intervalsMs.Add(began-previous);previous=began;var reading=await client.ReadSweepFrequencyAsync(sweep.Channel,i%10==0);if(!reading.Running)throw new Exception("Anlık okuma sırasında sweep durdu.");tracker.Observe(reading.Frequency);samples.Add(reading.Frequency);double elapsed=timing.Elapsed.TotalMilliseconds-began;responseMs.Add(elapsed);if(elapsed<10)await Task.Delay(TimeSpan.FromMilliseconds(10-elapsed));}pauseRead=!(await client.StopSweepAsync()).Running;}
        catch(Exception ex){error=ex.ToString();}
        finally{if(before is not null&&sweep is not null){try{await client.StopSweepAsync();for(int i=1;i<=2;i++)await client.ApplyAsync(i,before.Channels[i-1]);await client.SetGlobalAsync(":s2b"+before.SelectedChannel);var after=await client.RefreshAsync(false);restored=before.Channels.SequenceEqual(after.Channels)&&before.Output==after.Output&&before.Trace==after.Trace&&before.Power==after.Power&&before.Phase==after.Phase&&before.SelectedChannel==after.SelectedChannel;Show(after,true);}catch(Exception ex){error+=" Restore: "+ex;}}File.WriteAllText(path,JsonSerializer.Serialize(new{Passed=runRead&&pauseRead&&restored&&samples.Distinct().Count()>1&&error is null,RunFlagOne=runRead,StopFlagZero=pauseRead,ObservedCompletedCycles=tracker.Completed,TraceProgress=tracker.Progress,TargetIntervalMilliseconds=10,AverageResponseMilliseconds=responseMs.Count>0?responseMs.Average():0,AverageActualIntervalMilliseconds=intervalsMs.Count>0?intervalsMs.Average():0,FrequencySamples=samples,FrequencyChanged=samples.Distinct().Count()>1,SettingsRestored=restored,Error=error},new JsonSerializerOptions{WriteIndented=true}));}}
}





