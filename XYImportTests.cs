using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace MHS5200A.Studio;
public static class XYImportTests
{
    public static async Task Run(List<string> passed,string fixturePath)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var text=XYCustomPaths.Text("Işık 12","Segoe UI");var route=XYCustomPaths.Join(text);var pair=XYShapes.FromPath(route);pair.Validate();Check(text.Count>0&&pair.X.Length==2048&&pair.Y.Length==2048,"Türkçe yazı hatları eşlenmiş 2048 X/Y örneğine çevriliyor");
        bool rejected=false;try{XYCustomPaths.Text("  ","Arial");}catch(ArgumentException){rejected=true;}Check(rejected,"Boş metin çizim oluşturamıyor");
        var routes=new[]{new[]{new Point(0,0),new Point(1,0)},new[]{new Point(2,2),new Point(3,2)}};var joined=XYCustomPaths.Join(routes);Check(joined[0]==joined[^1]&&joined.Any(p=>p==new Point(1,0))&&joined.Any(p=>p==new Point(3,2)),"Ayrı çizgiler izlenip geri dönülerek periyot kapanıyor");
        var boxes=new[]{new[]{new Point(0,0),new Point(2,0),new Point(2,4),new Point(0,4),new Point(0,0)},new[]{new Point(3,1),new Point(5,1),new Point(5,3),new Point(3,3),new Point(3,1)}};
        var edgeRoute=XYCustomPaths.Join(boxes);bool OnBox(Point p,Point q,Point[] box)=>Enumerable.Range(0,box.Length-1).Any(i=>Math.Abs(Vector.CrossProduct(q-p,box[i+1]-box[i]))<1e-8&&Math.Abs(Vector.CrossProduct(p-box[i],box[i+1]-box[i]))<1e-8&&p.X>=Math.Min(box[i].X,box[i+1].X)-1e-8&&p.X<=Math.Max(box[i].X,box[i+1].X)+1e-8&&q.X>=Math.Min(box[i].X,box[i+1].X)-1e-8&&q.X<=Math.Max(box[i].X,box[i+1].X)+1e-8&&p.Y>=Math.Min(box[i].Y,box[i+1].Y)-1e-8&&p.Y<=Math.Max(box[i].Y,box[i+1].Y)+1e-8&&q.Y>=Math.Min(box[i].Y,box[i+1].Y)-1e-8&&q.Y<=Math.Max(box[i].Y,box[i+1].Y)+1e-8);
        var bridges=Enumerable.Range(1,edgeRoute.Length-1).Where(i=>(edgeRoute[i]-edgeRoute[i-1]).Length>1e-8&&!boxes.Any(b=>OnBox(edgeRoute[i-1],edgeRoute[i],b))).ToArray();Check(bridges.Length==2&&bridges.All(i=>Math.Abs((edgeRoute[i]-edgeRoute[i-1]).Length-1)<1e-8),"Harf bağlantısı köşeler yerine en yakın kenarlardan kısa köprü kuruyor ve aynı köprüden dönüyor");
        var crossing=XYCustomPaths.Join(new[]{new[]{new Point(-1,0),new Point(1,0)},new[]{new Point(0,-1),new Point(0,1)}});Check(crossing.Contains(new Point(0,0))&&Enumerable.Range(1,crossing.Length-1).All(i=>Math.Abs(crossing[i].X-crossing[i-1].X)<1e-8||Math.Abs(crossing[i].Y-crossing[i-1].Y)<1e-8),"Kesişen çizgiler uçlardan çapraz bağlanmak yerine birleşme noktasını kullanıyor");
        var white=Enumerable.Repeat((byte)255,64*64).ToArray();rejected=false;try{XYImageTrace.Trace(white,64,64,true,40,false,30);}catch(InvalidDataException){rejected=true;}Check(rejected,"Boş fotoğrafın kenarlarında sahte çerçeve üretilmiyor");
        var pixels=(byte[])white.Clone();for(int x=10;x<=52;x++){pixels[10*64+x]=0;pixels[52*64+x]=0;}for(int y=10;y<=52;y++){pixels[y*64+10]=0;pixels[y*64+52]=0;}
        var result=XYImageTrace.Trace(pixels,64,64,false,128,false,30);var traced=XYShapes.FromPath(XYCustomPaths.Join(result.Paths));traced.Validate();Check(result.Paths.Count>0&&traced.RawX.Concat(traced.RawY).All(v=>v is >=0 and <=4095),"Tek piksel çizim iskeleti kaybolmadan DAC örneklerine dönüşüyor");
        var edges=XYImageTrace.Trace(pixels,64,64,true,20,false,30);Check(edges.Paths.Count>0,"Fotoğraf modu Sobel kenarlarından çizgi yolları buluyor");
        var inverse=pixels.Select(v=>(byte)(255-v)).ToArray();Check(XYImageTrace.Trace(inverse,64,64,false,128,true,30).Paths.Count>0,"Koyu zemin üzerindeki açık çizim ters renk seçeneğiyle okunuyor");
        string file=Path.Combine(Path.GetTempPath(),"mhs-xy-import-"+Guid.NewGuid()+".png");try{var bitmap=BitmapSource.Create(64,64,96,96,PixelFormats.Gray8,null,pixels,64);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var output=File.Create(file))encoder.Save(output);var loaded=XYImageTrace.Load(file);Check(loaded.Width==64&&loaded.Height==64&&loaded.Gray.Length==4096,"PNG dosyası yerel belleğe doğru okunuyor");File.Delete(file);Check(!File.Exists(file),"Görsel dosyası açık kilit bırakılmadan serbest bırakılıyor");}finally{if(File.Exists(file))File.Delete(file);}
        var transparent=new byte[64*64*4];var alpha=BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,transparent,64*4);try{var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(alpha));using(var output=File.Create(file))png.Save(output);Check(XYImageTrace.Load(file).Gray.All(v=>v==255),"Saydam PNG arka planı siyah yerine beyaz kabul ediliyor");}finally{if(File.Exists(file))File.Delete(file);}
        CreateFixture(fixturePath);var photo=XYImageTrace.Load(fixturePath);Check(XYImageTrace.Trace(photo.Gray,photo.Width,photo.Height,true,40,false,30).Paths.Count>0,"Çok parçalı çizim görseli fotoğraf modu ile içeri aktarılıyor");
        var source=new XYSourcePanel(new System.Windows.Controls.ComboBox());source.SetText("XY");await Task.Delay(10);Check(source.IsCustom&&source.Paths?.Count>0,"Metin kaynağı hazır şekillerden bağımsız oluşturuluyor");source.UseMouse();source.AddStroke(new[]{new Point(-.8,.5),new Point(-.2,.5)});source.AddStroke(new[]{new Point(.2,-.4),new Point(.7,-.4)});Check(source.IsMouse&&source.Paths?.Count==2,"Fare çiziminde ayrı kalem hareketleri korunuyor");
        var manual=XYShapes.FromCanvas(XYCustomPaths.Join(source.Paths!));Check(manual.X.Max()<.71&&manual.X.Min()>-.81&&manual.Y.Max()<.51&&manual.Y.Min()>-.41,"Fare koordinatları otomatik ortalanmadan çizildiği yerde kalıyor");manual.Validate();Check(manual.RawX.Length==2048&&manual.RawY.Length==2048,"Fare çizimi eşlenmiş iki Arb dalgası oluşturuyor");source.UndoStroke();Check(source.Paths?.Count==1,"Fare çiziminde Geri Al son çizgiyi kaldırıyor");source.UsePreset();source.UseMouse();Check(source.Paths?.Count==1,"Kaynak değiştirilince fare çizimi korunuyor");source.ClearStrokes();Check(source.Paths is null,"Fare çizimi temizlenince önceki dalga gönderilemiyor");source.Stop();
    }
    static void CreateFixture(string path)
    {
        var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(Brushes.White,null,new Rect(0,0,320,240));var pen=new Pen(Brushes.Black,4){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            dc.DrawGeometry(null,pen,Geometry.Parse("M 70,95 L 58,30 L 120,65 C 145,50 175,50 200,65 L 260,30 L 248,100 C 280,180 225,210 160,210 C 85,210 35,165 70,95 Z"));
            dc.DrawEllipse(null,pen,new Point(115,120),13,18);dc.DrawEllipse(null,pen,new Point(205,120),13,18);dc.DrawGeometry(null,pen,Geometry.Parse("M 145,152 L 175,152 L 160,165 Z M 160,165 Q 142,185 130,173 M 160,165 Q 178,185 190,173 M 100,153 L 25,140 M 100,165 L 22,175 M 220,153 L 295,140 M 220,165 L 298,175"));}
        var bitmap=new RenderTargetBitmap(320,240,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=File.Create(path);encoder.Save(stream);
    }
}


