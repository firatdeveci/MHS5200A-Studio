using System.Globalization;
using System.IO;
using System.Text.Json;
namespace MHS5200A.Studio;
public sealed class WaveDocument
{
    public const int Count=2048;
    double[] values=new double[Count];readonly Stack<double[]> undo=new(),redo=new();
    public IReadOnlyList<double> Values=>values;public bool CanUndo=>undo.Count>0;public bool CanRedo=>redo.Count>0;
    public static int Encode(double n)=>Math.Clamp((int)Math.Round(2048+n*2048),0,4095);
    public int[] Raw()=>values.Select(Encode).ToArray();
    public event Action? Changed;
    public void ClearHistory(){undo.Clear();redo.Clear();}
    public void Begin(){undo.Push((double[])values.Clone());if(undo.Count>40){var keep=undo.Take(40).Reverse().ToArray();undo.Clear();foreach(var item in keep)undo.Push(item);}redo.Clear();}
    public void Stroke(int from,double a,int to,double b){from=Math.Clamp(from,0,Count-1);to=Math.Clamp(to,0,Count-1);if(from>to){(from,to)=(to,from);(a,b)=(b,a);}for(int i=from;i<=to;i++)values[i]=Math.Clamp(from==to?b:a+(b-a)*(i-from)/(to-from),-1,1);Changed?.Invoke();}
    public void Replace(IEnumerable<double> input,bool remember=true){var next=input.ToArray();if(next.Length!=Count||next.Any(v=>!double.IsFinite(v)||v< -1||v>1))throw new InvalidDataException("2048 adet −1…+1 aralığında örnek gerekli.");if(remember)Begin();else redo.Clear();values=next;Changed?.Invoke();}
    public void LoadRaw(IEnumerable<int> input){var raw=input.ToArray();if(raw.Length!=Count||raw.Any(v=>v is <0 or >4095))throw new InvalidDataException("Bellekte düzenlenebilir dalga yok; 2048 adet 0–4095 örnek gerekli.");Replace(raw.Select(v=>(v-2048)/2048d));}
    public void Generate(int shape){Replace(Enumerable.Range(0,Count).Select(i=>{double t=i/(double)Count;return shape switch{0=>Math.Sin(t*2*Math.PI),1=>t<.5?1d:-1,2=>1-4*Math.Abs(t-.5),3=>2*t-1,4=>1-2*t,_=>0};}));}
    public void Transform(double gain,double offset){if(!double.IsFinite(gain)||!double.IsFinite(offset)||Math.Abs(gain)>10||Math.Abs(offset)>2)throw new ArgumentException("Çarpan −10…10, offset −2…2 olmalı.");Replace(values.Select(v=>Math.Clamp(v*gain+offset,-1,1)));}
    public void Rotate(double degrees){if(!double.IsFinite(degrees))throw new ArgumentException("Geçerli bir faz girin.");int shift=(int)Math.Round((degrees%360)/360*Count);var next=new double[Count];for(int i=0;i<Count;i++)next[i]=values[((i-shift)%Count+Count)%Count];Replace(next);}
    public void Mirror()=>Replace(values.Reverse());public void Invert()=>Replace(values.Select(v=>-v));
    public void Normalize(){double max=values.Max(v=>Math.Abs(v));if(max>0)Replace(values.Select(v=>v/max));}
    public void Undo(){if(!CanUndo)return;redo.Push(values);values=undo.Pop();Changed?.Invoke();}public void Redo(){if(!CanRedo)return;undo.Push(values);values=redo.Pop();Changed?.Invoke();}
    public string ToJson()=>JsonSerializer.Serialize(new{Format="MHS5200A.Waveform",Version=1,Samples=Raw()},new JsonSerializerOptions{WriteIndented=true});
    public string ToCsv()=>"Index;Normalized;Raw\n"+string.Join("\n",values.Select((v,i)=>$"{i};{v.ToString("R",CultureInfo.InvariantCulture)};{Encode(v)}"));
    public static int[] ParseFile(string text)
    {
        if(text.TrimStart().StartsWith('{')){using var json=JsonDocument.Parse(text);if(json.RootElement.GetProperty("Format").GetString()!="MHS5200A.Waveform"||json.RootElement.GetProperty("Version").GetInt32()!=1)throw new InvalidDataException("Desteklenmeyen dalga dosyası.");return ValidateRaw(json.RootElement.GetProperty("Samples").EnumerateArray().Select(v=>v.GetInt32()).ToArray());}
        var lines=text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s.Length>0&&!s.StartsWith('#')).ToArray();
        if(lines.Length>0&&lines[0].Equals("Index;Normalized;Raw",StringComparison.OrdinalIgnoreCase))return ValidateRaw(lines.Skip(1).Select(s=>int.Parse(s.Split(';')[2],CultureInfo.InvariantCulture)).ToArray());
        bool raw=lines.Length>0&&lines[0].Equals("Raw",StringComparison.OrdinalIgnoreCase),normalized=lines.Length>0&&lines[0].Equals("Normalized",StringComparison.OrdinalIgnoreCase);if(raw||normalized)lines=lines.Skip(1).ToArray();
        var numbers=lines.Select(s=>double.Parse(s.Replace(',','.'),CultureInfo.InvariantCulture)).ToArray();if(numbers.Length!=Count||numbers.Any(v=>!double.IsFinite(v)))throw new InvalidDataException("Dosyada tam 2048 sayısal örnek olmalı.");raw=raw||!normalized&&numbers.Any(v=>v>1||v< -1);if(raw){if(numbers.Any(v=>v!=Math.Truncate(v)))throw new InvalidDataException("Ham örnekler tam sayı olmalı.");return ValidateRaw(numbers.Select(v=>checked((int)v)).ToArray());}if(numbers.Any(v=>v< -1||v>1))throw new InvalidDataException("Normalize örnekler −1…+1 aralığında olmalı.");return numbers.Select(Encode).ToArray();
    }
    static int[] ValidateRaw(int[] raw){if(raw.Length!=Count||raw.Any(v=>v is <0 or >4095))throw new InvalidDataException("Dosyada 2048 adet 0–4095 örnek olmalı.");return raw;}
}



