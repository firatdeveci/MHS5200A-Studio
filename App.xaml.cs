using System.IO;
using System.Text.Json;
using System.Windows;
namespace MHS5200A.Studio;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if(e.Args.Contains("--self-test")) {
            var results=new List<string>();
            try {
                void Check(bool value,string name){if(!value)throw new Exception(name);results.Add(name);}
                Check(Protocol.Frequency(1,2908)==":s1f290800","Frekans ×100");
                Check(Protocol.Frequency(2,.01)==":s2f1","0,01 Hz çözünürlük");
                Check(Protocol.Amplitude(1,5,false)==":s1a500","0 dB genlik ×100");
                Check(Protocol.Amplitude(2,.5,true)==":s2a500","−20 dB genlik ×1000");
                Check(Protocol.Duty(1,42.1)==":s1d421","Duty ×10");
                Check(Protocol.Parse(":r1f",":r1f0000290800")==290800,"Sıfır dolgulu cevap ayrıştırma");
                bool rejected=false;try{Protocol.Parse(":r1f",":r2f123");}catch(IOException){rejected=true;}Check(rejected,"Yanlış komut cevabını reddetme");
                rejected=false;try{Protocol.Validate(new(0,double.NaN,1,0,50,false,false));}catch(ArgumentException){rejected=true;}Check(rejected,"NaN reddetme");
                rejected=false;try{Protocol.Validate(new(0,1000,20,0,50,true,false));}catch(ArgumentException){rejected=true;}Check(rejected,"−20 dB genlik sınırı");
                rejected=false;try{Protocol.Parse(":r1b",":r1b###");}catch(IOException){rejected=true;}Check(rejected,"Hatalı sayısal yanıt reddetme");
                File.WriteAllText(e.Args.Last(),JsonSerializer.Serialize(new{Passed=true,Tests=results},new JsonSerializerOptions{WriteIndented=true}));Shutdown(0);
            } catch(Exception ex){File.WriteAllText(e.Args.Last(),ex.ToString());Shutdown(1);}return;
        }
        Localization.Initialize(!e.Args.Any(a=>a.Contains("test")));
        if(e.Args.Contains("--english"))Localization.SetLanguage(true,false);
        base.OnStartup(e);
    }
}

