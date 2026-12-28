using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;
namespace MHS5200A.Studio;
public static class AmplitudeInput
{
    public static void Attach(TextBox box,Func<double> maximum)
    {
        bool updating=false;
        void Normalize(bool commit){if(updating||(!commit&&!box.IsKeyboardFocusWithin))return;if(!double.TryParse(box.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double value)||!double.IsFinite(value))return;double bounded=Math.Clamp(value,0,maximum());if(value==bounded)return;updating=true;try{box.Text=bounded.ToString("0.###",CultureInfo.InvariantCulture);box.CaretIndex=box.Text.Length;}finally{updating=false;}}
        box.ToolTip="Genlik: 0–20 Vpp (±10 V tepe). −20 dB: 0–2 Vpp.";
        box.TextChanged+=(_,_)=>Normalize(false);box.LostKeyboardFocus+=(_,_)=>Normalize(true);box.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter)Normalize(true);};
    }
}
