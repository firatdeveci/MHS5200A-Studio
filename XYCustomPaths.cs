using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
namespace MHS5200A.Studio;
public static class XYCustomPaths
{
    public static IReadOnlyList<Point[]> Text(string text,string font)
    {
        if(string.IsNullOrWhiteSpace(text)||text.Length>32)throw new ArgumentException("1–32 karakter yazın; kısa yazılar daha ayrıntılı görünür.");
        var formatted=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily(font),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),100,Brushes.White,1);
        var geometry=formatted.BuildGeometry(new Point(0,0)).GetFlattenedPathGeometry(.6,ToleranceType.Absolute);var paths=new List<Point[]>();
        foreach(var figure in geometry.Figures){var points=new List<Point>{figure.StartPoint};foreach(var segment in figure.Segments){if(segment is PolyLineSegment poly)points.AddRange(poly.Points);else if(segment is LineSegment line)points.Add(line.Point);}if(figure.IsClosed&&points[^1]!=points[0])points.Add(points[0]);if(points.Count>2)paths.Add(points.Select(p=>new Point(p.X,-p.Y)).ToArray());}
        if(paths.Count==0)throw new InvalidDataException("Bu yazıda çizilebilir hat bulunamadı.");return paths;
    }
    public static Point[] Join(IReadOnlyList<Point[]> input)
    {
        var paths=input.Where(p=>p.Length>=2).Select(p=>(Point[])p.Clone()).ToArray();if(paths.Length==0)throw new InvalidDataException("Çizilebilir yol bulunamadı.");if(paths.Sum(p=>p.Length)>200000||paths.Length>500)throw new InvalidDataException("Görsel çok ayrıntılı; detay sayısını azaltın.");
        if(paths.SelectMany(p=>p).Any(p=>!double.IsFinite(p.X)||!double.IsFinite(p.Y)))throw new InvalidDataException("Çizim koordinatları geçersiz.");
        // A minimum spanning tree connects contours at their closest edges.
        // Each excursion returns along its own bridge and existing contour, never across a glyph.
        int count=paths.Length,root=Enumerable.Range(0,count).MaxBy(i=>Length(paths[i]));var visited=new bool[count];var parent=Enumerable.Repeat(-1,count).ToArray();var distance=Enumerable.Repeat(double.PositiveInfinity,count).ToArray();var parentAt=new double[count];var childAt=new double[count];var bounds=paths.Select(p=>new Rect(new Point(p.Min(q=>q.X),p.Min(q=>q.Y)),new Point(p.Max(q=>q.X),p.Max(q=>q.Y)))).ToArray();distance[root]=0;
        for(int step=0;step<count;step++){
            int node=Enumerable.Range(0,count).Where(i=>!visited[i]).MinBy(i=>distance[i]);visited[node]=true;
            for(int other=0;other<count;other++){if(visited[other])continue;double dx=Math.Max(0,Math.Max(bounds[node].Left-bounds[other].Right,bounds[other].Left-bounds[node].Right)),dy=Math.Max(0,Math.Max(bounds[node].Top-bounds[other].Bottom,bounds[other].Top-bounds[node].Bottom));if(dx*dx+dy*dy>=distance[other])continue;
                var link=Closest(paths[node],paths[other],distance[other]);if(link.Distance<distance[other]){distance[other]=link.Distance;parent[other]=node;parentAt[other]=link.A;childAt[other]=link.B;}}
        }
        var children=Enumerable.Range(0,count).Select(_=>new List<int>()).ToArray();for(int i=0;i<count;i++)if(parent[i]>=0)children[parent[i]].Add(i);var output=new List<Point>();
        Point At(int node,double t){int index=Math.Min(paths[node].Length-2,(int)t);return paths[node][index]+(paths[node][index+1]-paths[node][index])*(t-index);}
        void Visit(int node,double entry){
            var path=paths[node];bool closed=(path[0]-path[^1]).Length<1e-8;double end=path.Length-1;
            var events=Enumerable.Range(0,path.Length).Select(i=>(T:(double)i,Child:-1)).Concat(children[node].Select(i=>(T:parentAt[i],Child:i))).Append((T:entry,Child:-1)).OrderBy(e=>closed?(e.T-entry+end)%end:e.T).ThenBy(e=>e.Child).ToArray();
            void Emit((double T,int Child) e){output.Add(At(node,e.T));if(e.Child>=0){Visit(e.Child,childAt[e.Child]);output.Add(At(node,e.T));}}
            output.Add(At(node,entry));
            if(closed){foreach(var e in events)Emit(e);output.Add(At(node,entry));}
            else{var right=events.Where(e=>e.T>=entry).ToArray();foreach(var e in right)Emit(e);foreach(var e in right.Reverse())output.Add(At(node,e.T));output.Add(At(node,entry));var left=events.Where(e=>e.T<entry).Reverse().ToArray();foreach(var e in left)Emit(e);foreach(var e in left.Reverse())output.Add(At(node,e.T));output.Add(At(node,entry));}
        }
        Visit(root,0);return output.ToArray();
    }
    static (double Distance,double A,double B) Closest(Point[] a,Point[] b,double best)
    {
        double at=0,bt=0;void Check(Point p,Point q,double x,double y){double d=(p-q).LengthSquared;if(d<best){best=d;at=x;bt=y;}}
        static double Cross(Vector x,Vector y)=>x.X*y.Y-x.Y*y.X;
        for(int i=0;i<a.Length-1;i++)for(int j=0;j<b.Length-1;j++){
            var u=a[i+1]-a[i];var v=b[j+1]-b[j];double cross=Cross(u,v);if(Math.Abs(cross)>1e-15){var delta=b[j]-a[i];double t=Cross(delta,v)/cross,s=Cross(delta,u)/cross;if(t>=0&&t<=1&&s>=0&&s<=1)return(0,i+t,j+s);}
            for(int k=0;k<2;k++){double t=v.LengthSquared==0?0:Math.Clamp(Vector.Multiply(a[i+k]-b[j],v)/v.LengthSquared,0,1);Check(a[i+k],b[j]+v*t,i+k,j+t);t=u.LengthSquared==0?0:Math.Clamp(Vector.Multiply(b[j+k]-a[i],u)/u.LengthSquared,0,1);Check(a[i]+u*t,b[j+k],i+t,j+k);}if(best<1e-20)return(best,at,bt);
        }return(best,at,bt);
    }
    public static double Length(IReadOnlyList<Point> points){double length=0;for(int i=1;i<points.Count;i++)length+=(points[i]-points[i-1]).Length;return length;}
    public static Point[] Simplify(IReadOnlyList<Point> p,double tolerance)
    {
        if(p.Count<3)return p.ToArray();var keep=new bool[p.Count];keep[0]=keep[^1]=true;var stack=new Stack<(int A,int B)>();stack.Push((0,p.Count-1));
        while(stack.Count>0){var (a,b)=stack.Pop();double farthest=tolerance*tolerance;int at=-1;for(int i=a+1;i<b;i++){var delta=p[b]-p[a];double f=delta.LengthSquared==0?0:Math.Clamp(Vector.Multiply(p[i]-p[a],delta)/delta.LengthSquared,0,1);double d=(p[i]-(p[a]+delta*f)).LengthSquared;if(d>farthest){farthest=d;at=i;}}if(at>=0){keep[at]=true;stack.Push((a,at));stack.Push((at,b));}}
        return p.Where((_,i)=>keep[i]).ToArray();
    }
}
