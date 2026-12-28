using System.Windows.Controls;
namespace MHS5200A.Studio;
public static class InteractionTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        Check(DigitWheel.Exponent("1234.56",1)==2&&DigitWheel.Exponent("1234.56",7)==-2&&DigitWheel.Exponent("-12,34",4)==-1,"Basamak hesabı yüzler, ondalık, virgül ve negatif sayıları destekliyor");
        var input=new TextBox{Text="999.50"};input.Select(0,1);DigitWheel.Adjust(input,120,0,25e6,2);Check(input.Text=="1099.50"&&input.SelectionStart==1,"Basamak artışında elde oluşsa da yüzler basamağı korunuyor");DigitWheel.Adjust(input,120,0,25e6,2);Check(input.Text=="1199.50","Ardışık tekerlek aynı seçili basamağı değiştirmeye devam ediyor");
        input.Text="0.09";input.Select(3,1);DigitWheel.Adjust(input,120,0,20,3);Check(input.Text=="0.10"&&input.SelectionStart==3,"Ondalık elde ve sıfırlar korunuyor");var fine=new TextBox{Text="1"};fine.Select(0,1);DigitWheel.Adjust(fine,120,0,20,4,false,System.Windows.Input.ModifierKeys.Control);DigitWheel.Adjust(fine,120,0,20,4,false,System.Windows.Input.ModifierKeys.Control);Check(fine.Text=="1.2","Ctrl ile ardışık hassas ayar basamağı her adımda küçültmüyor");input.IsEnabled=false;DigitWheel.Adjust(input,120,0,20,3);Check(input.Text=="0.10","Kilitli giriş basamaklı tekerlekten etkilenmiyor");
        var tracker=new SweepTracker();tracker.Begin(100,1000,false);foreach(double f in new[]{100d,500,950,120,900,150})tracker.Observe(f);Check(tracker.Completed==2,"Artan sweep başlangıca dönüşlerden iki tamamlanan tur sayıyor");
        tracker.Begin(1000,100,false);foreach(double f in new[]{1000d,500,130,950})tracker.Observe(f);Check(tracker.Completed==1,"Azalan sweep yönü doğru yorumlanıyor");tracker.Begin(100,10000,true);tracker.Observe(1000);Check(Math.Abs(tracker.Progress!.Value-.5)<1e-9,"Logaritmik iz zaman ekseninde doğru ilerliyor");tracker.Observe(9000);tracker.Observe(110);Check(tracker.Completed==1,"Logaritmik sweep tur dönüşü sayılıyor");
        tracker.ResetCount();tracker.Observe(9000);tracker.Suspend();tracker.Observe(110);Check(tracker.Completed==0,"Sekme görünmezken kaçırılan turlar tahmin edilmiyor");Check(!tracker.Observe(double.NaN)&&!tracker.Observe(100000),"Hatalı frekans iz ve sayacı değiştirmiyor");
        using var fake=new DeviceClient(cmd=>throw new Exception("Canlı A/B cihaza komut gönderdi"));var editor=new WaveEditorPanel(fake,f=>f(),_=>{},_=>{});
        Check(Math.Abs(editor.Document.Values[256]-.5)<1e-9,"Canlı A/B başlangıçta seçilen çarpım sonucunu gösteriyor");var original=editor.Document.Values.ToArray();editor.TestSourceWheel(true,"offset",120);await Task.Delay(100);Check(!editor.Document.Values.SequenceEqual(original),"A/B tekerlek değişimi düğmesiz canlı sonuca yansıyor");var live=editor.Document.Values.ToArray();editor.TestLive(false);editor.TestSourceWheel(true,"offset",-120);await Task.Delay(100);Check(editor.Document.Values.SequenceEqual(live),"Canlı kapatılınca kaynak değişimi serbest çizimi ezmiyor");editor.TestCombine(2);Check(editor.Document.Values.SequenceEqual(original),"Canlı kapalıyken Sonucu Oluştur kullanılabiliyor");editor.Stop();
    }
}

