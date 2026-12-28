using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;
namespace MHS5200A.Studio;
public static class DigitWheel
{
    public static int Exponent(string text,int caret)
    {
        if(text.IndexOfAny(['e','E'])>=0)return 0;
        int at=Math.Clamp(caret,0,text.Length);while(at<text.Length&&!char.IsDigit(text[at]))at++;if(at==text.Length){at=text.Length-1;while(at>=0&&!char.IsDigit(text[at]))at--;}if(at<0)return 0;
        int dot=text.IndexOfAny(['.',',']);if(dot<0)dot=text.Length;
        return at<dot?text[(at+1)..dot].Count(char.IsDigit):-text[(dot+1)..(at+1)].Count(char.IsDigit);
    }
    public static bool Adjust(TextBox box,int delta,double minimum,double maximum,int precision=4,bool wrap=false,ModifierKeys? modifiers=null)
    {
        if(delta==0||!box.IsEnabled||!double.TryParse(box.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double current)||!double.IsFinite(current))return false;
        int selectedExponent=Exponent(box.Text,box.IsKeyboardFocusWithin||box.SelectionLength>0?box.SelectionStart:box.Text.Length);int exponent=selectedExponent;var keys=modifiers??Keyboard.Modifiers;
        if(keys.HasFlag(ModifierKeys.Control))exponent--;else if(keys.HasFlag(ModifierKeys.Shift))exponent++;
        exponent=Math.Clamp(exponent,-precision,12);double step=Math.Pow(10,exponent);double next=current+Math.Sign(delta)*Math.Max(1,Math.Abs(delta)/120d)*step;
        if(wrap)next=(next%360+360)%360;else next=Math.Clamp(next,minimum,maximum);next=Math.Round(next,precision,MidpointRounding.AwayFromZero);
        int dot=box.Text.IndexOfAny(['.',',']);int fraction=Math.Min(precision,Math.Max(-exponent,dot<0?0:box.Text.Length-dot-1));string format="0"+(fraction>0?"."+new string('0',fraction):"");box.Text=next.ToString(format,CultureInfo.InvariantCulture);
        int selected=FindDigit(box.Text,Math.Clamp(selectedExponent,-precision,12));if(selected>=0)box.Select(selected,1);return true;
    }
    public static void SelectDigit(TextBox box,int exponent){int at=FindDigit(box.Text,exponent);if(at>=0)box.Select(at,1);}
    static int FindDigit(string text,int exponent){for(int i=0;i<text.Length;i++)if(char.IsDigit(text[i])&&Exponent(text,i)==exponent)return i;return -1;}
    public static void SyncText(TextBox box,double value,string format){if(box.IsKeyboardFocusWithin&&double.TryParse(box.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double current)&&Math.Abs(current-value)<1e-9)return;box.Text=value.ToString(format,CultureInfo.InvariantCulture);}
}


