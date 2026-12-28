using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace MHS5200A.Studio;
public sealed record XYRaster(byte[] Gray,int Width,int Height,BitmapSource Thumbnail);
public sealed record XYImageResult(IReadOnlyList<Point[]> Paths,int Detected);
public static class XYImageTrace
{
    public static XYRaster Load(string path)
    {
        using var stream=File.OpenRead(path);var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand);var frame=decoder.Frames[0];int width=frame.PixelWidth,height=frame.PixelHeight;stream.Position=0;
        var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;if(width>=height&&width>384)image.DecodePixelWidth=384;else if(height>384)image.DecodePixelHeight=384;image.EndInit();image.Freeze();
        var converted=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);int w=converted.PixelWidth,h=converted.PixelHeight;var pixels=new byte[w*h*4];converted.CopyPixels(pixels,w*4,0);var gray=new byte[w*h];for(int i=0;i<gray.Length;i++){int j=i*4,alpha=pixels[j+3],luma=(29*pixels[j]+150*pixels[j+1]+77*pixels[j+2])>>8;gray[i]=(byte)((luma*alpha+255*(255-alpha))/255);}return new(gray,w,h,image);
    }
    public static XYImageResult Trace(byte[] gray,int w,int h,bool photo,int threshold,bool invert,int maximum)
    {
        if(w<3||h<3||w>384||h>384||gray.Length!=w*h||threshold is <1 or >254||maximum is <1 or >100)throw new ArgumentException("Görsel/eşik parametreleri geçersiz.");
        var smooth=(byte[])gray.Clone();for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){int sum=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)sum+=gray[(y+dy)*w+x+dx];smooth[y*w+x]=(byte)(sum/9);}
        var mask=new bool[gray.Length];for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){int at=y*w+x;if(photo){int gx=-smooth[at-w-1]+smooth[at-w+1]-2*smooth[at-1]+2*smooth[at+1]-smooth[at+w-1]+smooth[at+w+1];int gy=-smooth[at-w-1]-2*smooth[at-w]-smooth[at-w+1]+smooth[at+w-1]+2*smooth[at+w]+smooth[at+w+1];mask[at]=Math.Sqrt(gx*gx+gy*gy)/4>=threshold;}else mask[at]=(invert?255-gray[at]:gray[at])<threshold;}
        Thin(mask,w,h);var paths=Paths(mask,w,h).Where(p=>XYCustomPaths.Length(p)>=5).OrderByDescending(p=>XYCustomPaths.Length(p)).ToArray();
        if(paths.Length==0)throw new InvalidDataException("Çizgi bulunamadı. Eşiği düşürün veya Fotoğraf/Çizim modunu değiştirin.");var selected=paths.Take(maximum).Select(p=>XYCustomPaths.Simplify(p,photo?1:.7)).Where(p=>p.Length>=2).ToArray();if(selected.Length==0)throw new InvalidDataException("Yeterli çizgi bulunamadı.");return new(selected,paths.Length);
    }
    static void Thin(bool[] data,int w,int h)
    {
        var removed=new List<int>();for(int iteration=0;iteration<48;iteration++){bool changed=false;for(int pass=0;pass<2;pass++){removed.Clear();for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){int i=y*w+x;if(!data[i])continue;bool[] p=[data[i-w],data[i-w+1],data[i+1],data[i+w+1],data[i+w],data[i+w-1],data[i-1],data[i-w-1]];int count=p.Count(v=>v),transitions=0;for(int j=0;j<8;j++)if(!p[j]&&p[(j+1)%8])transitions++;if(count<2||count>6||transitions!=1)continue;if(pass==0?(p[0]&&p[2]&&p[4]||p[2]&&p[4]&&p[6]):(p[0]&&p[2]&&p[6]||p[0]&&p[4]&&p[6]))continue;removed.Add(i);}foreach(int i in removed)data[i]=false;changed|=removed.Count>0;}if(!changed)break;}
    }
    static IEnumerable<Point[]> Paths(bool[] data,int w,int h)
    {
        var nodes=Enumerable.Range(0,data.Length).Where(i=>data[i]).ToArray();var neighbors=new Dictionary<int,int[]>();foreach(int at in nodes){int x=at%w,y=at/w;var list=new List<int>();for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){if(dx==0&&dy==0||x+dx<0||x+dx>=w||y+dy<0||y+dy>=h)continue;int n=at+dy*w+dx;if(!data[n])continue;if(dx!=0&&dy!=0&&(data[at+dx]||data[at+dy*w]))continue;list.Add(n);}neighbors[at]=list.ToArray();}
        var edges=new HashSet<long>();long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        var paths=new List<Point[]>();
        void Walk(int from,int next){var points=new List<Point>{new(from%w,-from/w)};int previous=from,current=next;edges.Add(Key(from,next));while(true){points.Add(new(current%w,-current/w));var candidates=neighbors[current].Where(n=>!edges.Contains(Key(current,n))).ToArray();if(candidates.Length==0)break;int vx=current%w-previous%w,vy=current/w-previous/w;int following=candidates.OrderByDescending(n=>{double nx=n%w-current%w,ny=n/w-current/w;return (vx*nx+vy*ny)/Math.Sqrt((vx*vx+vy*vy)*(nx*nx+ny*ny));}).First();edges.Add(Key(current,following));previous=current;current=following;}if(points.Count>1)paths.Add(points.ToArray());}
        foreach(int node in nodes.OrderBy(n=>neighbors[n].Length==1?0:1))foreach(int next in neighbors[node])if(!edges.Contains(Key(node,next)))Walk(node,next);
        foreach(int node in nodes)foreach(int next in neighbors[node])if(!edges.Contains(Key(node,next)))Walk(node,next);return paths;
    }
}


