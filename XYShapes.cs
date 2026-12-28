using System.IO;
using System.Windows;
namespace MHS5200A.Studio;
public sealed record XYDrawing(double[] X,double[] Y)
{
    public int[] RawX=>X.Select(WaveDocument.Encode).ToArray();public int[] RawY=>Y.Select(WaveDocument.Encode).ToArray();
    public void Validate(){if(X.Length!=2048||Y.Length!=2048||X.Concat(Y).Any(v=>!double.IsFinite(v)||Math.Abs(v)>1))throw new InvalidDataException("XY çizimi iki adet 2048 örnekli −1…+1 dalga içermeli.");}
}
public static class XYShapes
{
    public static readonly string[] Names=["Kalp","Palmiye","Çember","Yıldız","Sonsuzluk","Lissajous","Kelebek","Spiral"];
    public static XYDrawing Create(int shape,double rotation=0,double size=.9,bool mirrorX=false,bool mirrorY=false)
    {
        if(shape<0||shape>=Names.Length||!double.IsFinite(rotation)||!double.IsFinite(size)||size<=0||size>1)throw new ArgumentException("Şekil ve boyut (%1–100) değerlerini kontrol edin.");
        var path=new List<Point>();const int count=4096;
        switch(shape){
            case 0:for(int i=0;i<=count;i++){double t=2*Math.PI*i/count;path.Add(new(16*Math.Pow(Math.Sin(t),3),13*Math.Cos(t)-5*Math.Cos(2*t)-2*Math.Cos(3*t)-Math.Cos(4*t)));}break;
            case 1:Palm(path);break;
            case 2:for(int i=0;i<=count;i++){double t=2*Math.PI*i/count;path.Add(new(Math.Cos(t),Math.Sin(t)));}break;
            case 3:for(int i=0;i<=10;i++){double angle=Math.PI/2+2*Math.PI*i/10,r=i%2==0?1:.43;path.Add(new(r*Math.Cos(angle),r*Math.Sin(angle)));}break;
            case 4:for(int i=0;i<=count;i++){double t=2*Math.PI*i/count,d=1+Math.Pow(Math.Cos(t),2);path.Add(new(Math.Sin(t)/d,Math.Sin(t)*Math.Cos(t)/d));}break;
            case 5:for(int i=0;i<=count;i++){double t=2*Math.PI*i/count;path.Add(new(Math.Sin(3*t+Math.PI/2),Math.Sin(2*t)));}break;
            case 6:for(int i=0;i<=count;i++){double t=12*Math.PI*i/count,r=Math.Exp(Math.Cos(t))-2*Math.Cos(4*t)-Math.Pow(Math.Sin(t/12),5);path.Add(new(Math.Sin(t)*r,Math.Cos(t)*r));}break;
            case 7:for(int i=0;i<=count/2;i++){double t=6*Math.PI*i/(count/2),r=.05+.95*i/(count/2d);path.Add(new(r*Math.Cos(t),r*Math.Sin(t)));}path.AddRange(path.AsEnumerable().Reverse().ToArray());break;
        }
        return FromPath(path,rotation,size,mirrorX,mirrorY);
    }
    public static XYDrawing FromPath(IEnumerable<Point> input,double rotation=0,double size=.9,bool mirrorX=false,bool mirrorY=false)
    {
        var path=input.ToList();if(path.Count<2||path.Any(p=>!double.IsFinite(p.X)||!double.IsFinite(p.Y))||!double.IsFinite(rotation)||!double.IsFinite(size)||size<=0||size>1)throw new ArgumentException("Geçerli bir çizgi yolu ve %1–100 boyut gerekli.");
        double angleRad=rotation%360*Math.PI/180,c=Math.Cos(angleRad),s=Math.Sin(angleRad);for(int i=0;i<path.Count;i++){double x=path[i].X*(mirrorX?-1:1),y=path[i].Y*(mirrorY?-1:1);path[i]=new(x*c-y*s,x*s+y*c);}
        double centerX=(path.Max(p=>p.X)+path.Min(p=>p.X))/2,centerY=(path.Max(p=>p.Y)+path.Min(p=>p.Y))/2;
        double extent=Math.Max(path.Max(p=>p.X)-path.Min(p=>p.X),path.Max(p=>p.Y)-path.Min(p=>p.Y))/2;
        if(extent<=1e-12)throw new ArgumentException("Çizim yolu tek bir noktadan oluşamaz.");
        return Resample(path.Select(p=>new Point((p.X-centerX)/extent*size,(p.Y-centerY)/extent*size)).ToArray());
    }
    public static XYDrawing FromCanvas(IEnumerable<Point> input,double rotation=0,double size=1,bool mirrorX=false,bool mirrorY=false)
    {
        var path=input.ToArray();if(path.Length<2||path.Any(p=>!double.IsFinite(p.X)||!double.IsFinite(p.Y)||Math.Abs(p.X)>1||Math.Abs(p.Y)>1)||!double.IsFinite(rotation)||!double.IsFinite(size)||size<=0||size>1)throw new ArgumentException("Geçerli çizim ve boyut gerekli.");
        double a=rotation*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
        var rotated=path.Select(p=>{double x=p.X*(mirrorX?-1:1),y=p.Y*(mirrorY?-1:1);return new Point(x*c-y*s,x*s+y*c);}).ToArray();
        double scale=size/Math.Max(1,rotated.Max(p=>Math.Max(Math.Abs(p.X),Math.Abs(p.Y))));
        return Resample(rotated.Select(p=>new Point(p.X*scale,p.Y*scale)).ToArray());
    }
    static XYDrawing Resample(IReadOnlyList<Point> input)
    {
        var points=input.ToList();if((points[^1]-points[0]).Length>1e-9)points.Add(points[0]);var lengths=new double[points.Count];for(int i=1;i<points.Count;i++)lengths[i]=lengths[i-1]+(points[i]-points[i-1]).Length;
        if(lengths[^1]<=1e-12)throw new InvalidDataException("Çizim yolu boş.");var x=new double[2048];var y=new double[2048];int segment=1;
        for(int i=0;i<2048;i++){double distance=lengths[^1]*i/2048;while(segment<points.Count-1&&lengths[segment]<distance)segment++;double span=lengths[segment]-lengths[segment-1],t=span>1e-12?(distance-lengths[segment-1])/span:0;var p=points[segment-1]+(points[segment]-points[segment-1])*t;x[i]=Math.Clamp(p.X,-1,1);y[i]=Math.Clamp(p.Y,-1,1);}
        var result=new XYDrawing(x,y);result.Validate();return result;
    }
    static void Palm(List<Point> p)
    {
        Point crown=new(.03,.46);p.Add(new(-.1,-1));Curve(p,p[^1],new(-.16,-.20),crown,80);
        var leaves=new[]{
            (Outer:new Point(-.75,.75),Tip:new Point(-1,.05),Inner:new Point(-.5,.32)),
            (Outer:new Point(-.65,1.05),Tip:new Point(-.94,.55),Inner:new Point(-.4,.62)),
            (Outer:new Point(-.23,1.18),Tip:new Point(-.45,1.05),Inner:new Point(-.08,.7)),
            (Outer:new Point(.18,1.26),Tip:new Point(.55,1.04),Inner:new Point(.37,.73)),
            (Outer:new Point(.9,1.05),Tip:new Point(1,.58),Inner:new Point(.55,.59)),
            (Outer:new Point(.95,.58),Tip:new Point(.95,-.05),Inner:new Point(.55,.23))};
        foreach(var leaf in leaves){Curve(p,crown,leaf.Outer,leaf.Tip,100);Curve(p,leaf.Tip,leaf.Inner,crown,100);var vein=new List<Point>{crown};var middle=new Point((leaf.Outer.X+leaf.Inner.X)/2,(leaf.Outer.Y+leaf.Inner.Y)/2);Curve(vein,crown,middle,leaf.Tip,60);p.AddRange(vein.Skip(1));p.AddRange(vein.AsEnumerable().Reverse().Skip(1));}
        Curve(p,crown,new(.08,-.20),new(.1,-1),80);p.Add(new(-.1,-1));
    }
    static void Curve(List<Point> list,Point a,Point control,Point b,int count){for(int i=1;i<=count;i++){double t=i/(double)count,u=1-t;list.Add(new(u*u*a.X+2*u*t*control.X+t*t*b.X,u*u*a.Y+2*u*t*control.Y+t*t*b.Y));}}
}


