using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
namespace MHS5200A.Studio;
public sealed class WaveOperandPanel
{
    public Grid Content{get;}=new(){Margin=new Thickness(10)};
    readonly ComboBox shape=new(){ItemsSource=new[]{"Sinüs","Kare","Üçgen","Testere ↑","Testere ↓","Tam Dalga Sinüs","Yarım Dalga Sinüs","Kosinüs","Editörden Alınan","Sıfır"}};
    readonly TextBox cycles=new(){Text="1"},gain=new(){Text="1"},offset=new(){Text="0"},phase=new(){Text="0"};
    readonly TextBlock title;readonly WaveThumbnail preview=new();
    double[]? custom;double[] samples=new double[2048];readonly string name,color;
    public event Action? Changed;
    public bool IsValid{get;private set;}public IReadOnlyList<double> Samples=>samples;
    public WaveOperandPanel(string name,string color,int initial,Func<IReadOnlyList<double>> current)
    {
        this.name=name;this.color=color;title=Ui.Text(name,13,color);
        foreach(var height in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})Content.RowDefinitions.Add(new(){Height=height});
        var heading=new DockPanel();var copy=Ui.Button("Editörden Al",()=>{custom=current().ToArray();cycles.Text="1";gain.Text="1";offset.Text="0";phase.Text="0";shape.SelectedIndex=8;Update();});copy.FontSize=10;copy.Padding=new Thickness(6,3,6,3);copy.Margin=new Thickness(4,0,0,0);DockPanel.SetDock(copy,Dock.Right);heading.Children.Add(copy);heading.Children.Add(title);Content.Children.Add(heading);
        preview.Color=Ui.Brush(color);preview.Margin=new Thickness(0,5,0,5);Grid.SetRow(preview,1);Content.Children.Add(preview);
        shape.Margin=new Thickness(0,0,0,5);shape.FontSize=11;Grid.SetRow(shape,2);Content.Children.Add(shape);
        var parameters=new Grid();for(int i=0;i<4;i++)parameters.ColumnDefinitions.Add(new());
        int column=0;foreach(var (label,input) in new[]{("Periyot",cycles),("Çarpan",gain),("Offset",offset),("Faz °",phase)}){var cell=new StackPanel{Margin=new Thickness(column==0?0:4,0,0,0)};cell.Children.Add(Ui.Text(label,9,"#95AAC5"));input.FontSize=11;input.Padding=new Thickness(3);input.Height=26;input.Margin=new Thickness(0,3,0,0);cell.Children.Add(input);Grid.SetColumn(cell,column++);parameters.Children.Add(cell);input.TextChanged+=(_,_)=>Update();input.PreviewMouseWheel+=(_,e)=>{e.Handled=true;if(input.IsEnabled)Increment(input,e.Delta,Keyboard.Modifiers);};}
        cycles.ToolTip="Görünümdeki periyot sayısı: 0,01–32";gain.ToolTip="Normalize genlik çarpanı";offset.ToolTip="Normalize offset: −2…+2";phase.ToolTip="Faz kaydırma (derece)";foreach(var box in new[]{cycles,gain,offset,phase})box.ToolTip+=" · Tekerlek: seçili basamağı değiştir · Ctrl: daha hassas · Shift: daha hızlı";Grid.SetRow(parameters,3);Content.Children.Add(parameters);
        shape.SelectionChanged+=(_,_)=>Update();shape.SelectedIndex=initial;
    }
    static double Number(TextBox box){if(!double.TryParse(box.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double value)||!double.IsFinite(value))throw new ArgumentException("Geçerli bir sayı girin.");return value;}
    void Increment(TextBox box,int delta,ModifierKeys modifiers)=>DigitWheel.Adjust(box,delta,box==cycles?.01:box==gain?-10:box==offset?-2:0,box==cycles?32:box==gain?10:box==offset?2:360,4,box==phase,modifiers);
    internal void TestWheel(string field,int delta){var box=field switch{"cycles"=>cycles,"gain"=>gain,"offset"=>offset,_=>phase};box.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,delta){RoutedEvent=Mouse.PreviewMouseWheelEvent});}
    internal double TestValue(string field)=>Number(field switch{"cycles"=>cycles,"gain"=>gain,"offset"=>offset,_=>phase});
    void Update(){try{samples=WaveMath.Generate(shape.SelectedIndex,Number(cycles),Number(gain),Number(offset),Number(phase),custom);IsValid=true;title.Text=name;title.Foreground=Ui.Brush(color);preview.Data=samples;preview.ToolTip="Normalize −1…+1 · 2048 örnek";}catch(Exception ex){IsValid=false;title.Text=name+" · !";title.Foreground=Brushes.SandyBrown;preview.Data=null;preview.ToolTip=ex.Message;}preview.InvalidateVisual();Changed?.Invoke();}
}
public sealed class WaveThumbnail:FrameworkElement
{
    public IReadOnlyList<double>? Data;public Brush Color=Brushes.Turquoise;
    protected override void OnRender(DrawingContext dc){double w=ActualWidth,h=ActualHeight;if(w<20||h<12)return;dc.DrawRoundedRectangle(Ui.Brush("#09121E"),null,new Rect(0,0,w,h),5,5);var grid=new Pen(Ui.Brush("#24354A"),1);for(int i=1;i<4;i++)dc.DrawLine(grid,new(w*i/4,5),new(w*i/4,h-5));dc.DrawLine(grid,new(6,h/2),new(w-6,h/2));if(Data is null)return;var curve=new StreamGeometry();using(var c=curve.Open()){for(int i=0;i<2048;i+=2){var p=new Point(6+(w-12)*i/2047,(h/2)-(h-12)/2*Data[i]);if(i==0)c.BeginFigure(p,false,false);else c.LineTo(p,true,false);}}dc.DrawGeometry(null,new Pen(Color,1.6),curve);}
}




