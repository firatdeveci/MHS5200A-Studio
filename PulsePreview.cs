using System.Globalization;
using System.Windows;
using System.Windows.Media;
namespace MHS5200A.Studio;
public sealed class PulsePreview:FrameworkElement
{
    PulseSettings? settings;
    public void Update(PulseSettings? value){settings=value;InvalidateVisual();}
    internal static Point[] Samples(PulseSettings p){p.Validate();var points=new List<Point>{new(0,-p.Amplitude/2)};for(int i=0;i<3;i++){double time=i*p.PeriodNs;points.Add(new(time,p.Amplitude/2));points.Add(new(time+p.WidthNs,p.Amplitude/2));points.Add(new(time+p.WidthNs,-p.Amplitude/2));points.Add(new(time+p.PeriodNs,-p.Amplitude/2));}return points.ToArray();}
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;if(w<100||h<70)return;
        dc.DrawRoundedRectangle(Ui.Brush("#09121E"),null,new Rect(0,0,w,h),7,7);
        FormattedText Text(string value,int size=11,string color="#BDD0E8")=>new(Localization.T(value),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,Ui.Brush(color),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        void Draw(string value,double x,double y,int size=11)=>dc.DrawText(Text(value,size),new Point(x,y));
        if(settings is not PulseSettings p){Draw("Geçerli Darbe Parametrelerini Girin",16,18,13);return;}
        double l=54,r=w-20,t=30,b=h-40;if(b<=t)return;
        double factor=p.PeriodNs>=1e9?1e9:p.PeriodNs>=1e6?1e6:p.PeriodNs>=1000?1000:1;
        string unit=factor==1e9?"s":factor==1e6?"ms":factor==1000?"µs":"ns";
        string Duration(double ns)=>$"{ns/factor:0.###} {unit}";
        Draw("Gerilim (V)",12,6,12);
        string summary=$"t = {Duration(p.WidthNs)}    T = {Duration(p.PeriodNs)}";var header=Text(summary);dc.DrawText(header,new Point(Math.Max(120,w-header.Width-18),7));
        var grid=new Pen(Ui.Brush("#24354A"),1);var axis=new Pen(Ui.Brush("#6D829A"),1);
        // Fixed bipolar voltage axis: −12 V to +12 V, with zero at the center.
        for(int i=0;i<=4;i++){double y=b-(b-t)*i/4;dc.DrawLine(grid,new(l,y),new(r,y));if(i%2==0){var tick=Text((-12+i*6).ToString());dc.DrawText(tick,new Point(l-tick.Width-8,y-tick.Height/2));}}
        for(int i=0;i<=3;i++){double x=l+(r-l)*i/3;dc.DrawLine(grid,new(x,t),new(x,b));var tick=Text((i*p.PeriodNs/factor).ToString("0.###"));dc.DrawText(tick,new Point(x-tick.Width/2,b+4));}
        dc.DrawLine(axis,new(l,t),new(l,b));dc.DrawLine(axis,new(l,b),new(r,b));dc.DrawLine(axis,new(l,(t+b)/2),new(r,(t+b)/2));
        var title=Text($"Zaman ({unit})",12);dc.DrawText(title,new Point((l+r-title.Width)/2,h-18));
        var samples=Samples(p);var geometry=new StreamGeometry();using(var c=geometry.Open()){for(int i=0;i<samples.Length;i++){var point=new Point(l+samples[i].X/(3*p.PeriodNs)*(r-l),(t+b)/2-samples[i].Y/24*(b-t));if(i==0)c.BeginFigure(point,false,false);else c.LineTo(point,true,false);}}
        dc.DrawGeometry(null,new Pen(Ui.Brush("#B09BFF"),2),geometry);
        if(p.Amplitude>0){double high=(t+b)/2-(p.Amplitude/2)/24*(b-t);var value=Text($"{p.Amplitude:0.##} Vpp",11,"#CDBFFF");double x=l+(r-l)*.5;dc.DrawText(value,new Point(x,Math.Max(t,high-value.Height-3)));}
    }
}



