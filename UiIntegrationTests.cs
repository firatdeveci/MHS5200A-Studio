using System.Windows;
namespace MHS5200A.Studio;
public static class UiIntegrationTests
{
    public static async Task Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var initial=new ChannelState(0,1000,5,0,50,false,false);
        var requests=new List<ChannelState>();
        var held=new TaskCompletionSource();
        var started=new TaskCompletionSource();
        bool block=true;
        var panel=new ChannelPanel(1,"#39D5C8",async(ch,s)=>{requests.Add(s);if(block){started.TrySetResult();await held.Task;}return s;});
        panel.Load(initial,0);panel.SetEnabled(true);
        panel.TestEdit("frequency","2000");var first=panel.TestFlush();await started.Task;
        panel.TestEdit("frequency","3000");panel.Sync(initial,0);
        Check(panel.Read().Frequency==3000,"Geri okuma yeni yazılan değeri ezmiyor");
        block=false;held.SetResult();await first;
        Check(requests.Count==2&&requests[^1].Frequency==3000,"Gönderim sürerken gelen son değer kaybolmuyor");
        int count=requests.Count;panel.TestWheel("frequency",120);await panel.TestFlush();if(requests.Count!=count+1||requests[^1].Frequency!=3001)throw new Exception($"Tekerlek: hedef={requests[^1].Frequency}, alan={panel.Read().Frequency}, istek={requests.Count}, önceki={count}, tuş={System.Windows.Input.Keyboard.Modifiers}");Check(true,"Frekans tekerleği doğrudan gönderiliyor");
        panel.TestWheel("amplitude",120);await panel.TestFlush();Check(requests[^1].Amplitude==6,"Genlik tekerleği doğrudan gönderiliyor");
        panel.TestWheel("duty",-120);await panel.TestFlush();Check(requests[^1].Duty==49,"Duty tekerleği doğrudan gönderiliyor");
        panel.TestWheel("offset",120);await panel.TestFlush();Check(requests[^1].Offset==1,"Offset tekerleği doğrudan gönderiliyor");
        count=requests.Count;panel.TestEdit("frequency","abc");await panel.TestFlush();Check(requests.Count==count,"Geçersiz metin cihaza gönderilmiyor");
        panel.TestEdit("frequency","1234,56");await panel.TestFlush();Check(requests[^1].Frequency==1234.56,"Virgüllü sayısal giriş doğrudan gönderiliyor");
                panel.TestEdit("duty","48");await Task.Delay(150);Check(requests[^1].Duty==48,"Sayı yazımı 50 ms sonra düğmesiz gönderiliyor");
        count=requests.Count;panel.TestGraph();await Task.Delay(300);Check(requests.Count==count,"Grafik ölçekleri donanım komutu göndermiyor");
        panel.TestAttenuation(true);await panel.TestFlush();Check(Math.Abs(requests[^1].Amplitude-.6)<.000001&&requests[^1].Attenuated,"−20 dB değişimi genliği fiziksel ölçeğe taşıyor");
        panel.TestAttenuation(false);await panel.TestFlush();Check(Math.Abs(requests[^1].Amplitude-6)<.000001&&!requests[^1].Attenuated,"0 dB dönüşü genliği geri ölçekliyor");
        panel.TestInvert();await panel.TestFlush();Check(requests[^1].Inverted==true,"Tersle anahtarı doğrudan gönderiyor");panel.TestInvert();await panel.TestFlush();Check(requests[^1].Inverted==false,"Tersle anahtarı geri kapatılabiliyor");
        panel.SetEnabled(false);count=requests.Count;panel.TestWheel("frequency",120);await panel.TestFlush();Check(requests.Count==count,"Bağlantı yokken tekerlek yazım yapmıyor");
        var switchButton=new StatusSwitch("Çıkış");switchButton.SetState(true);var brush=switchButton.TrackBrush;switchButton.SetState(true);Check(ReferenceEquals(brush,switchButton.TrackBrush),"Aynı durum geri okununca düğme rengi yeniden oluşturulmuyor");switchButton.SetState(false);Check(switchButton.Value==false&&!ReferenceEquals(brush,switchButton.TrackBrush),"Yalnız kendi durumu değişen düğme görünüm değiştiriyor");
        panel.Compare(initial,initial,90,true);Check(panel.PreviewElement.Overlay&&panel.PreviewElement.First==initial&&panel.PreviewElement.Second==initial&&panel.PreviewElement.ComparisonPhase==90,"Faz karşılaştırması iki sinyali ve faz farkını taşıyor");panel.Compare(initial,initial,90,false);Check(!panel.PreviewElement.Overlay,"Faz karşılaştırması kapanınca tek sinyal görünümüne dönüyor");
        var fixedWidth=switchButton.Width;var fixedHeight=switchButton.Height;switchButton.SetState(true);Check(switchButton.Width==fixedWidth&&switchButton.Height==fixedHeight,"Açık/kapalı anahtarı sabit boyutlu");switchButton.SetState(false);Check(((System.Windows.Media.SolidColorBrush)switchButton.TrackBrush).Color==Ui.Brush("#B54452").Color,"Kapalı anahtar kırmızı");
        var selector=new ChannelSwitch();selector.SetState(1);Check(((System.Windows.Media.SolidColorBrush)selector.SliderBrush).Color==Ui.Brush("#3DD6C6").Color,"CH1 seçimi grafikle aynı turkuaz renkte");selector.SetState(2);Check(selector.Channel==2&&selector.Width==170&&((System.Windows.Media.SolidColorBrush)selector.SliderBrush).Color==Ui.Brush("#B09BFF").Color,"CH2 seçimi sabit boyutta mor renkte");
        var answers=new Dictionary<string,string>{{":r8b","0"},{":r0c","5212A1234567"},{":r1b","0"},{":r2b","1"},{":r3b","0"},{":r9b","0"},{":r1p","0"},{":rab","0"},{":rbb","0"}};
        foreach(int ch in new[]{1,2})foreach(var pair in new[]{("y","1"),("w","0"),("f","100000"),("a","1000"),("o","120"),("d","500")})answers[$":r{ch}{pair.Item1}"]=pair.Item2;
        var commands=new List<string>();using var fake=new DeviceClient(cmd=>{commands.Add(cmd);if(cmd.StartsWith(":s")){answers[":r"+cmd[2..4]]=cmd[4..];return "ok";}return cmd+answers[cmd];});
        var baseline=await fake.RefreshAsync();commands.Clear();var result=await fake.SetGlobalAsync(":s1b1");Check(commands.SequenceEqual(new[]{":s1b1",":r1b"})&&result.Output,"Çıkış anahtarı yalnızca 1 yazma + 1 geri okuma yapıyor");Check(result.Channels.SequenceEqual(baseline.Channels),"Çıkış değişimi kanal ayarlarını değiştirmiyor");
        foreach(var cmd in new[]{":s3b1",":s9b1",":s2b2",":s1p90"}){commands.Clear();await fake.SetGlobalAsync(cmd);Check(commands.Count==2&&commands[1]==Protocol.GlobalQuery(cmd),cmd+" yalnızca kendi durumunu doğruluyor");}
        await ArbitraryIntegrationTests.Run(passed);
        var a=new ChannelState(0,1000,4,0,50,false,false);
        Check(Math.Abs(WavePreview.Voltage(a,.000125,0)-WavePreview.Voltage(a with{Frequency=2000},.000125,0))>.1,"Grafik frekans değişimini sabit zamanda gösteriyor");
        Check(Math.Abs(WavePreview.Voltage(a with{Amplitude=8},.000125,0)-2*WavePreview.Voltage(a,.000125,0))<.000001,"Grafik genliği doğru ölçekliyor");
        var square=a with{Wave=1};Check(WavePreview.Voltage(square with{Duty=25},.0005,0)<0&&WavePreview.Voltage(square with{Duty=75},.0005,0)>0,"Grafik duty değişimini gösteriyor");
        Check(Math.Abs(WavePreview.Voltage(a with{Offset=50},.000125,0)-WavePreview.Voltage(a,.000125,0)-1)<.000001,"Grafik offset değişimini gösteriyor");
        Check(Math.Abs(WavePreview.Voltage(a with{Inverted=true},.000125,0)+WavePreview.Voltage(a,.000125,0))<.000001,"Grafik terslemeyi gösteriyor");
    }
}










