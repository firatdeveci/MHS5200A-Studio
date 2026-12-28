using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace MHS5200A.Studio;
public sealed class StatusSwitch : Button
{
    readonly Border track=new(){Width=38,Height=22,CornerRadius=new CornerRadius(11),Background=Ui.Brush("#39495C"),Margin=new Thickness(12,0,0,0)};
    readonly Border thumb=new(){Width=16,Height=16,CornerRadius=new CornerRadius(8),Background=Ui.Brush("#E8EEF8"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(3)};
    bool initialized;
    public bool? Value {get;private set;}
    public StatusSwitch(string title)
    {
        SetResourceReference(StyleProperty,typeof(Button));Width=title=="Power Out"?160:125;Height=44;
        var content=new StackPanel{Orientation=Orientation.Horizontal};content.Children.Add(Ui.Text(title,14));track.Child=thumb;content.Children.Add(track);Content=content;Padding=new Thickness(12,8,12,8);
    }
    public void SetState(bool? state)
    {
        if(initialized&&Value==state)return;initialized=true;Value=state;
        track.Background=Ui.Brush(state.HasValue?(state.Value?"#177C66":"#B54452"):"#39495C");thumb.HorizontalAlignment=state==true?HorizontalAlignment.Right:HorizontalAlignment.Left;
    }
    public object TrackBrush=>track.Background;
}
public sealed class ChannelSwitch : Button
{
    readonly Border slider=new(){CornerRadius=new CornerRadius(6),Width=74,HorizontalAlignment=HorizontalAlignment.Left,Background=Ui.Brush("#3DD6C6")};
    readonly TextBlock first=Ui.Text("CH1",14),second=Ui.Text("CH2",14);
    public int Channel {get;private set;}=1;
    public event Action<int>? Requested;
    public ChannelSwitch()
    {
        SetResourceReference(StyleProperty,typeof(Button));Width=170;Height=44;Padding=new Thickness(4);ToolTip="CH1 / CH2 · Tıklayın veya sağa/sola sürükleyin";
        var grid=new Grid{Width=154,Height=32};grid.Children.Add(slider);var labels=new Grid();labels.ColumnDefinitions.Add(new());labels.ColumnDefinitions.Add(new());first.HorizontalAlignment=HorizontalAlignment.Center;second.HorizontalAlignment=HorizontalAlignment.Center;labels.Children.Add(first);Grid.SetColumn(second,1);labels.Children.Add(second);grid.Children.Add(labels);Content=grid;SetState(1);
        PreviewMouseLeftButtonDown+=(_,e)=>{CaptureMouse();e.Handled=true;};
        PreviewMouseMove+=(_,e)=>{if(IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)SetState(e.GetPosition(this).X<ActualWidth/2?1:2);};
        PreviewMouseLeftButtonUp+=(_,e)=>{if(!IsMouseCaptured)return;var target=e.GetPosition(this).X<ActualWidth/2?1:2;ReleaseMouseCapture();SetState(target);Requested?.Invoke(target);e.Handled=true;};
        PreviewKeyDown+=(_,e)=>{if(e.Key is Key.Left or Key.Right){int target=e.Key==Key.Left?1:2;SetState(target);Requested?.Invoke(target);e.Handled=true;}};
    }
    public void SetState(int channel)
    {
        Channel=channel;slider.HorizontalAlignment=channel==1?HorizontalAlignment.Left:HorizontalAlignment.Right;slider.Background=channel==1?Teal:Purple;first.Foreground=channel==1?Dark:Muted;second.Foreground=channel==2?Dark:Muted;
    }
    static readonly System.Windows.Media.Brush Teal=Ui.Brush("#3DD6C6"),Purple=Ui.Brush("#B09BFF"),Dark=Ui.Brush("#0C111B"),Muted=Ui.Brush("#A9BCD3");
    public object SliderBrush=>slider.Background;
}
