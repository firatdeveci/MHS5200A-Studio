namespace MHS5200A.Studio;
public static class WaveMathTests
{
    public static void Run(List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var a=WaveMath.Generate(0,1,1,0,0);var b=WaveMath.Generate(5,1,1,0,0);var product=WaveMath.Combine(a,b,2,true);
        Check(Math.Abs(product.Samples[256]-.5)<1e-9&&Math.Abs(product.Samples[1280]+.5)<1e-9,"Sinüs × tam dalga sinüs, örnek bazında beklenen yeni şekli oluşturuyor");
        Check(a[512]==1&&b[1536]==1,"Matematik işlemi kaynak A ve B sinyallerini değiştirmiyor");
        var operand=new WaveOperandPanel("A","#3DD6C6",0,()=>a);operand.TestWheel("cycles",120);Check(operand.TestValue("cycles")==2&&operand.IsValid,"Sinyal A/B periyot tekerleği örnekleri anlık güncelliyor");operand.TestWheel("gain",-120);operand.TestWheel("offset",120);operand.TestWheel("phase",120);Check(operand.TestValue("gain")==0&&operand.TestValue("offset")==1&&operand.TestValue("phase")==1,"Sinyal A/B çarpan, offset ve faz tekerlekleri çalışıyor");operand.Content.IsEnabled=false;operand.TestWheel("gain",120);Check(operand.TestValue("gain")==0,"Meşgul/kilitli kaynakta tekerlek değişiklik yapmıyor");
        var ones=Enumerable.Repeat(1d,2048).ToArray();var halves=Enumerable.Repeat(.5,2048).ToArray();
        var sum=WaveMath.Combine(ones,halves,0,true);Check(sum.Scaled&&sum.Samples.All(v=>v==1)&&sum.Clipped==0,"Toplamda taşan tepe biçim korunarak normalize ediliyor");
        var clipped=WaveMath.Combine(ones,halves,0,false);Check(clipped.Clipped==2048&&!clipped.Scaled&&clipped.Samples.All(v=>v==1),"Normalizasyon kapalıyken taşan örnekler kesiliyor ve sayılıyor");
        Check(WaveMath.Combine(ones,halves,1,false).Samples.All(v=>v==.5),"A − B çıkarma sırası korunuyor");
        Check(WaveMath.Combine(halves,ones,3,false).Samples.All(v=>v==.5),"A ÷ B bölme sırası korunuyor");
        var zero=WaveMath.Combine(ones,new double[2048],3,true);Check(zero.ZeroDivisors==2048&&zero.Samples.All(v=>v==0),"Sıfıra bölme NaN/sonsuzluk yerine sayılan sıfır örnekleri oluşturuyor");
        Check(WaveMath.Combine(ones,halves,4,true).Samples.All(v=>v==.75)&&WaveMath.Combine(ones,halves,5,true).Samples.All(v=>v==.5)&&WaveMath.Combine(ones,halves,6,true).Samples.All(v=>v==1),"Ortalama, minimum ve maksimum işlemleri doğru");
        Check(Math.Abs(WaveMath.Generate(0,2,1,0,0)[256]-1)<1e-9&&Math.Abs(WaveMath.Generate(0,1,1,0,90)[0]+1)<1e-9,"Kaynak sinyalin periyot ve faz ayarları örneklere yansıyor");
        Check(WaveMath.Generate(0,1,.5,.25,0)[0]==.25&&WaveMath.Generate(9,1,1,0,0).All(v=>v==0),"Kaynak çarpan/offset ve sıfır dalga doğru");
        var custom=WaveMath.Generate(8,1,1,0,0,a);Check(custom.SequenceEqual(a),"Editörden alınan kaynak örnekleri değişmeden korunabiliyor");
        using var client=new DeviceClient(cmd=>throw new Exception("Çizim işlemi cihaza komut gönderdi"));var panel=new WaveEditorPanel(client,f=>f(),_=>{},_=>{});var original=panel.Document.Values.ToArray();panel.TestCombine(0);Check(Math.Abs(panel.Document.Values[256]-Math.Sqrt(.5))<1e-9,"Sonucu Oluştur işlemi A×B sonucunu editör belgesine aktarıyor");panel.Document.Undo();Check(panel.Document.Values.SequenceEqual(original),"Matematik sonucu tek adımda geri alınabiliyor");panel.Stop();
    }
}


