using System.Globalization;
using System.IO;
namespace MHS5200A.Studio;
public sealed class ArbitraryWaveform
{
    readonly int[] values;
    readonly bool[] available;
    public int Slot {get;}
    public int Count=>values.Length;
    public int ReceivedSamples {get;}
    public bool IsComplete=>ReceivedSamples==Count;
    public bool IsErased=>IsComplete&&values.All(v=>v==ushort.MaxValue);
    public bool HasErasedSamples=>values.Where((_,i)=>available[i]).Any(v=>v==ushort.MaxValue);
    public int Minimum=>values.Where((_,i)=>available[i]).DefaultIfEmpty().Min();
    public int Maximum=>values.Where((_,i)=>available[i]).DefaultIfEmpty().Max();
    public IReadOnlyList<int> Samples {get;}
    public ArbitraryWaveform(int slot,IEnumerable<int> samples)
    {
        if(slot is <0 or >15)throw new ArgumentOutOfRangeException(nameof(slot));
        values=samples.ToArray();if(values.Length!=2048||values.Any(v=>v is <0 or >4095&&v!=ushort.MaxValue))throw new InvalidDataException("Arb verisi 2048 adet 12 bit örnek içermeli.");
        available=Enumerable.Repeat(true,2048).ToArray();ReceivedSamples=2048;Slot=slot;Samples=Array.AsReadOnly(values);
    }
    ArbitraryWaveform(int slot,IReadOnlyDictionary<int,int[]> parts)
    {
        Slot=slot;values=new int[2048];available=new bool[2048];
        foreach(var part in parts){if(part.Key is <0 or >15||part.Value.Length!=128||part.Value.Any(v=>v is <0 or >4095&&v!=ushort.MaxValue))throw new InvalidDataException("Arb parçası geçersiz.");Array.Copy(part.Value,0,values,part.Key*128,128);Array.Fill(available,true,part.Key*128,128);}
        ReceivedSamples=available.Count(x=>x);Samples=Array.AsReadOnly(values);
    }
    public static ArbitraryWaveform FromParts(int slot,IReadOnlyDictionary<int,int[]> parts)=>new(slot,parts);
    public bool TryNormalizedAt(double phase,out double value)
    {
        value=0;if(!double.IsFinite(phase))return false;
        double position=(phase-Math.Floor(phase))*values.Length;int first=(int)position;double fraction=position-first;int next=(first+1)%values.Length;
        if(!available[first]||values[first]==ushort.MaxValue||(fraction>1e-10&&(!available[next]||values[next]==ushort.MaxValue)))return false;
        double raw=values[first]+(values[next]-values[first])*fraction;value=(raw-2048)/2048.0;return true;
    }
    public double NormalizedAt(double phase)=>TryNormalizedAt(phase,out var value)?value:throw new InvalidOperationException("Bu Arb örneği henüz okunmadı.");
}
public static class ArbitraryProtocol
{
    public static string ReadCommand(int slot,int part)
    {
        if(slot is <0 or >15||part is <0 or >15)throw new ArgumentOutOfRangeException();
        return $":b{slot:X}{part:X}";
    }
    public static int[] ParsePart(int slot,int part,string response)
    {
        string prefix=ReadCommand(slot,part);
        if(!response.StartsWith(prefix,StringComparison.Ordinal))throw new InvalidDataException("Arb yanıt başlığı eşleşmiyor: "+prefix);
        var fields=response[prefix.Length..].Split(',');
        if(fields.Length!=128)throw new InvalidDataException($"Arb parçasında 128 örnek bekleniyordu, {fields.Length} geldi.");
        var values=new int[128];for(int i=0;i<values.Length;i++){if(fields[i]=="q535"){values[i]=ushort.MaxValue;continue;}if(!int.TryParse(fields[i],NumberStyles.None,CultureInfo.InvariantCulture,out values[i])||(values[i] is <0 or >4095&&values[i]!=ushort.MaxValue))throw new InvalidDataException("Arb örneği 0–4095 veya boş bellek işareti değil.");}
        return values;
    }
    public static int ParseWave(string command,string response)
    {
        if(!response.StartsWith(command,StringComparison.Ordinal))throw new InvalidDataException("Dalga türü yanıtı eşleşmiyor.");
        string raw=response[command.Length..];
        if(raw.Length==2&&raw[0]=='1'&&int.TryParse(raw[1..],NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out int slot))return 100+slot;
        int wave=Protocol.Parse(command,response);
        if(wave is >=32 and <=47)return wave+68;
        if(wave is >=0 and <=4 or >=100 and <=115)return wave;
        throw new InvalidDataException("Bilinmeyen dalga türü: "+raw);
    }
}

