using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
namespace MHS5200A.Studio;
public sealed class XYSourcePanel
{
    public ComboBox Mode{get;}=new(){ItemsSource=new[]{"Hazır Şekil","Kendi Yazım","Görsel / Fotoğraf","Fareyle Çiz"},SelectedIndex=0};
    public Grid Content{get;}=new(){Margin=new Thickness(0,9,0,0)};
    public IReadOnlyList<Point[]>? Paths{get;private set;}public bool Working{get;private set;}public bool IsCustom=>Mode.SelectedIndex!=0;
    public string Label{get;private set;}="Hazır Şekil";public string Message{get;private set;}="";public event Action? Changed;
    readonly ComboBox presets,fonts=new(){ItemsSource=new[]{"Segoe UI","Arial","Consolas","Segoe Print","Segoe Script"},SelectedIndex=4,Width=130},imageMode=new(){ItemsSource=new[]{"Fotoğraf","Çizim"},SelectedIndex=0,Width=100},detail=new(){ItemsSource=new[]{"Az Detay","Orta Detay","Çok Detay"},SelectedIndex=1,Width=110};
    readonly TextBox text=new(){Text="MHS5200A",MaxLength=32,MinWidth=60},threshold=new(){Text="40",Width=42,FontSize=12};
    readonly Image thumbnail=new(){Width=40,Height=30,Stretch=Stretch.Uniform};readonly TextBlock fileName=Ui.Text("Görsel Seçilmedi",11,"#95AAC5");readonly CheckBox invert=new(){Content="Ters",Margin=new Thickness(6,0,6,0),FontSize=11};
    readonly WrapPanel mouseRow=new(){Orientation=Orientation.Horizontal};readonly List<Point[]> strokes=new();public bool IsMouse=>Mode.SelectedIndex==3;
    readonly Grid textRow=new(),imageRow=new();readonly StackPanel presetRow=new(){Orientation=Orientation.Horizontal};
    readonly DispatcherTimer textTimer=new(){Interval=TimeSpan.FromMilliseconds(150)},imageTimer=new(){Interval=TimeSpan.FromMilliseconds(180)};
    XYRaster? raster;long revision;bool stopped,initializing;
    public XYSourcePanel(ComboBox presets)
    {
        this.presets=presets;presets.Width=155;presets.Margin=new Thickness(0);presetRow.Children.Add(Ui.Text("Şekil  ",12,"#95AAC5"));presetRow.Children.Add(presets);Content.Children.Add(presetRow);
        textRow.ColumnDefinitions.Add(new());textRow.ColumnDefinitions.Add(new(){Width=GridLength.Auto});textRow.ColumnDefinitions.Add(new(){Width=GridLength.Auto});text.Height=31;text.FontSize=13;text.ToolTip="Kısa metinler daha ayrıntılı görünür. En çok 32 karakter.";textRow.Children.Add(text);fonts.Height=31;fonts.Margin=new Thickness(8,0,8,0);Grid.SetColumn(fonts,1);textRow.Children.Add(fonts);var makeText=Ui.Button("Yazıyı Çiz",BuildText);makeText.Margin=new Thickness(0);makeText.Padding=new Thickness(8,5,8,5);Grid.SetColumn(makeText,2);textRow.Children.Add(makeText);Content.Children.Add(textRow);
        var row=new WrapPanel();var open=Ui.Button("Görsel Aç",Open);open.Margin=new Thickness(0,0,7,0);open.Padding=new Thickness(8,5,8,5);row.Children.Add(open);thumbnail.Margin=new Thickness(0,0,7,0);row.Children.Add(thumbnail);imageMode.Height=31;imageMode.Margin=new Thickness(0,0,6,0);row.Children.Add(imageMode);var thresholdLabel=Ui.Text("Eşik",11,"#95AAC5");thresholdLabel.Margin=new Thickness(0,0,6,0);thresholdLabel.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(thresholdLabel);threshold.Height=31;row.Children.Add(threshold);detail.Height=31;detail.Margin=new Thickness(6,0,0,0);row.Children.Add(detail);row.Children.Add(invert);var convert=Ui.Button("Çevir",()=>ConvertImage());convert.Margin=new Thickness(0);convert.Padding=new Thickness(8,5,8,5);row.Children.Add(convert);imageRow.Children.Add(row);Content.Children.Add(imageRow);
        var mouseHint=Ui.Text("Sol Tuşla Çiz · Bırakınca Yeni Hat",12,"#95AAC5");mouseHint.Margin=new Thickness(0,0,16,0);mouseHint.VerticalAlignment=VerticalAlignment.Center;mouseRow.Children.Add(mouseHint);var undo=Ui.Button("Geri Al",UndoStroke);undo.Margin=new Thickness(0,0,8,0);mouseRow.Children.Add(undo);var clear=Ui.Button("Temizle",ClearStrokes);clear.Margin=new Thickness(0);mouseRow.Children.Add(clear);Content.Children.Add(mouseRow);
        fileName.TextTrimming=TextTrimming.CharacterEllipsis;thumbnail.ToolTip=fileName;
        Mode.SelectionChanged+=(_,_)=>UpdateMode();text.TextChanged+=(_,_)=>ScheduleText();fonts.SelectionChanged+=(_,_)=>ScheduleText();textTimer.Tick+=(_,_)=>{textTimer.Stop();BuildText();};
        threshold.TextChanged+=(_,_)=>ScheduleImage();detail.SelectionChanged+=(_,_)=>ScheduleImage();invert.Checked+=(_,_)=>ScheduleImage();invert.Unchecked+=(_,_)=>ScheduleImage();imageMode.SelectionChanged+=(_,_)=>{if(initializing)return;initializing=true;threshold.Text=imageMode.SelectedIndex==0?"40":"128";initializing=false;ScheduleImage();};imageTimer.Tick+=async(_,_)=>{imageTimer.Stop();await ConvertImage();};
        threshold.PreviewMouseWheel+=(_,e)=>{e.Handled=true;DigitWheel.Adjust(threshold,e.Delta,1,254,0);};threshold.ToolTip="Fotoğrafta düşük eşik daha çok kenar bulur. Çizimde koyu pikseller bu eşikle seçilir.";detail.ToolTip="2048 nokta bütçesi için en belirgin 12 / 30 / 60 çizgi seçilir.";UpdateMode();
    }
    void UpdateMode(){revision++;textTimer.Stop();imageTimer.Stop();Paths=null;presetRow.Visibility=Mode.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;textRow.Visibility=Mode.SelectedIndex==1?Visibility.Visible:Visibility.Collapsed;imageRow.Visibility=Mode.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;mouseRow.Visibility=IsMouse?Visibility.Visible:Visibility.Collapsed;if(IsMouse){PublishStrokes();return;}if(Mode.SelectedIndex==0){Label="Hazır Şekil";Message="";Changed?.Invoke();}else if(Mode.SelectedIndex==1)BuildText();else{Label=raster is null?"Görsel":fileName.Text;Message=raster is null?"Görsel Aç ile bir fotoğraf veya çizim seçin.":"Görseli çizgiye çevirmek için Çevir düğmesini kullanın.";Changed?.Invoke();}}
    void ScheduleText(){if(Mode.SelectedIndex!=1||stopped)return;revision++;Paths=null;Message="Yazı hazırlanıyor…";Changed?.Invoke();textTimer.Stop();textTimer.Start();}
    void BuildText(){if(stopped||Mode.SelectedIndex!=1)return;revision++;textTimer.Stop();try{Paths=XYCustomPaths.Text(text.Text,fonts.SelectedItem?.ToString()??"Segoe UI");Label="Yazı: "+text.Text;Message=$"{Paths.Count} yazı hattı · Ayrı hatların geçişleri önizlemede görünür.";}catch(Exception ex){Paths=null;Message=ex.Message;}Changed?.Invoke();}
    void ScheduleImage(){if(Working||initializing||Mode.SelectedIndex!=2||raster is null||stopped)return;revision++;Paths=null;Message="Görsel ayarı değişti; çizgiler hazırlanıyor…";Changed?.Invoke();imageTimer.Stop();imageTimer.Start();}
    async Task Open(){var dialog=new OpenFileDialog{Title=Localization.T("XY İçin Fotoğraf veya Çizim Aç"),Filter=Localization.T("Görsel|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tüm Dosyalar|*.*")};if(dialog.ShowDialog()==true)await LoadImage(dialog.FileName);}
    public async Task LoadImage(string path)
    {
        if(Working||stopped)return;Mode.SelectedIndex=2;long token=++revision;Paths=null;raster=null;thumbnail.Source=null;Working=true;Mode.IsEnabled=false;imageRow.IsEnabled=false;Message="Görsel yerel olarak açılıyor…";Changed?.Invoke();
        try{var loaded=await Task.Run(()=>XYImageTrace.Load(path));if(stopped||token!=revision)return;raster=loaded;initializing=true;imageMode.SelectedIndex=loaded.Gray.Count(v=>v<25||v>230)>loaded.Gray.Length*.9?1:0;threshold.Text=imageMode.SelectedIndex==0?"40":"128";initializing=false;thumbnail.Source=loaded.Thumbnail;fileName.Text=Path.GetFileName(path);Label=fileName.Text;}
        catch(Exception ex){Message="Görsel açılamadı: "+ex.Message;}
        finally{Working=false;Mode.IsEnabled=true;imageRow.IsEnabled=true;}
        if(raster is not null&&!stopped&&token==revision)await ConvertImage();else Changed?.Invoke();
    }
    async Task ConvertImage()
    {
        if(Working||raster is null||stopped||Mode.SelectedIndex!=2)return;imageTimer.Stop();int limit=detail.SelectedIndex==0?12:detail.SelectedIndex==2?60:30;int level;if(!int.TryParse(threshold.Text,out level)||level is <1 or >254){Paths=null;Message="Eşik 1–254 arasında tam sayı olmalı.";Changed?.Invoke();return;}
        var snapshot=raster;bool photo=imageMode.SelectedIndex==0,reversed=invert.IsChecked==true;long token=++revision;Paths=null;Working=true;Mode.IsEnabled=false;imageRow.IsEnabled=false;Message="Görsel çizgi yollarına çevriliyor…";Changed?.Invoke();
        try{var result=await Task.Run(()=>XYImageTrace.Trace(snapshot.Gray,snapshot.Width,snapshot.Height,photo,level,reversed,limit));if(stopped||token!=revision)return;Paths=result.Paths;Label=fileName.Text;Message=$"{result.Paths.Count}/{result.Detected} çizgi · Fotoğraf çizgi olarak aktarılır; geçiş izleri görünür.";}
        catch(Exception ex){Paths=null;Message=ex.Message;}
        finally{Working=false;Mode.IsEnabled=true;imageRow.IsEnabled=true;}
        if(!stopped)Changed?.Invoke();
    }
    void PublishStrokes(){Paths=strokes.Count==0?null:strokes.ToArray();Label="Fare Çizimi";Message=strokes.Count==0?"Grafiğin kare alanında sol fare tuşunu basılı tutarak çizin.":$"{strokes.Count} çizgi · Ayrı hatlar arasında geçiş izi görünür.";Changed?.Invoke();}
    public void AddStroke(IEnumerable<Point> points){if(!IsMouse||Working||stopped)return;var path=XYCustomPaths.Simplify(points.ToArray(),.003);if(path.Length<2||XYCustomPaths.Length(path)<.005)return;if(strokes.Count>=100){Message="En çok 100 çizgi; Geri Al veya Temizle kullanın.";Changed?.Invoke();return;}strokes.Add(path);PublishStrokes();}
    public void UndoStroke(){if(strokes.Count>0)strokes.RemoveAt(strokes.Count-1);PublishStrokes();}
    public void ClearStrokes(){strokes.Clear();PublishStrokes();}
    public void UseMouse(){Mode.SelectedIndex=3;}
    public void SetText(string value){Mode.SelectedIndex=1;text.Text=value;BuildText();}
    public void UsePreset(){Mode.SelectedIndex=0;}
    public void Stop(){stopped=true;revision++;textTimer.Stop();imageTimer.Stop();}
}







