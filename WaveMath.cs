using System.IO;
namespace MHS5200A.Studio;
public sealed record WaveMathResult(double[] Samples,int Clipped,bool Scaled,int ZeroDivisors);
public static class WaveMath
{
    public static double[] Generate(int shape,double cycles,double gain,double offset,double phase,IReadOnlyList<double>? custom=null)
    {
        if(!double.IsFinite(cycles)||cycles<.01||cycles>32||!double.IsFinite(gain)||Math.Abs(gain)>10||!double.IsFinite(offset)||Math.Abs(offset)>2||!double.IsFinite(phase))throw new ArgumentException("Periyot 0,01–32; çarpan ±10; normalize offset ±2 olmalı.");
        if(shape==8&&(custom is null||custom.Count!=2048||custom.Any(v=>!double.IsFinite(v)||Math.Abs(v)>1)))throw new ArgumentException("Önce Editörden Al düğmesini kullanın.");
        var result=new double[2048];for(int i=0;i<result.Length;i++){double t=(i/2048d*cycles-(phase%360)/360)%1;if(t<0)t+=1;double sample=shape switch{0=>Math.Sin(2*Math.PI*t),1=>t<.5?1:-1,2=>1-4*Math.Abs(t-.5),3=>2*t-1,4=>1-2*t,5=>Math.Abs(Math.Sin(2*Math.PI*t)),6=>Math.Max(0,Math.Sin(2*Math.PI*t)),7=>Math.Cos(2*Math.PI*t),8=>Interpolate(custom!,t),9=>0,_=>throw new ArgumentException("Dalga türü geçersiz.")};result[i]=Math.Clamp(sample*gain+offset,-1,1);}return result;
    }
    static double Interpolate(IReadOnlyList<double> values,double phase){double at=phase*2048;int index=(int)at;return values[index]+(values[(index+1)%2048]-values[index])*(at-index);}
    public static WaveMathResult Combine(IReadOnlyList<double> a,IReadOnlyList<double> b,int operation,bool normalize)
    {
        if(a.Count!=2048||b.Count!=2048||a.Concat(b).Any(v=>!double.IsFinite(v)||v< -1||v>1)||operation is <0 or >6)throw new InvalidDataException("İki sinyal de 2048 adet −1…+1 örnek içermeli.");
        var data=new double[2048];int zeros=0;for(int i=0;i<data.Length;i++)data[i]=operation switch{0=>a[i]+b[i],1=>a[i]-b[i],2=>a[i]*b[i],3=>Math.Abs(b[i])<1e-9?Zero():a[i]/b[i],4=>(a[i]+b[i])/2,5=>Math.Min(a[i],b[i]),6=>Math.Max(a[i],b[i]),_=>0};
        double peak=data.Max(v=>Math.Abs(v));bool scaled=normalize&&peak>1;int clipped=!normalize?data.Count(v=>Math.Abs(v)>1):0;for(int i=0;i<data.Length;i++)data[i]=Math.Clamp(scaled?data[i]/peak:data[i],-1,1);return new(data,clipped,scaled,zeros);
        double Zero(){zeros++;return 0;}
    }
}

