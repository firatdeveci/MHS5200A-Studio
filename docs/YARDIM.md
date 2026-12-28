# MHS5200A Studio Yardım

**Türkçe** | [English](HELP.md)

[Bağlantı](#bağlantı) · [Sinyal Kontrolü](#sinyal-kontrolü) · [Sweep ve Darbe](#sweep-ve-darbe) · [Dalga Editörü](#dalga-editörü) · [XY Çizim](#xy-çizim) · [Sorun Giderme](#sorun-giderme)

Grafikler ayarlardan hesaplanan önizlemedir; gerçek çıkışı osiloskopla ölçün.

## Bağlantı

1. CH340 sürücüsünü kurun ve cihazı USB ile bağlayın.
2. **Portları Tara** ile COM portunu bulun, seçin ve **Bağlan**'a basın.

- Bağlanırken yalnızca cihazdaki ayarlar okunur, hiçbir ayar değiştirilmez.
- Bağlantıyı kesmek veya programı kapatmak çıkışın durumunu değiştirmez.
- Cihazın ön panelinde yaptığınız değişiklikleri **Cihazdan Yenile** ile okuyun.
- Seri haberleşme kayıtlarını sağ alttaki **Günlük** düğmesi gösterir.

## Sinyal Kontrolü

![Sinyal Kontrolü](images/sinyal-kontrolu.png)

- Değeri yazın veya kutunun üzerinde fare tekerleğini çevirin; değişiklik hemen gönderilir.
- Tekerlek, imlecin sağındaki basamağı değiştirir. **Ctrl** 10 kat hassas, **Shift** 10 kat kaba adım verir.
- **−20 dB** genliği 10'a böler.
- Faz kutusu seçiliyken CH1 ve CH2 aynı grafikte üst üste görünür.
- **Çıkış** iki kanal için ortaktır. CH1/CH2 seçimi ayrı bir çıkış anahtarı değildir.
- **Power Out** yalnızca opsiyonel güç amplifikatörü olan cihazlarda işe yarar.
- Genlik en çok 20 Vpp, −20 dB açıkken 2 Vpp'dir. Yazılımın frekans sınırı 25 MHz'dir; cihaz modelinizin sınırı daha düşük olabilir.

## Sweep ve Darbe

![Sweep ve Darbe](images/sweep-darbe.png)

- **Sweep:** Başlangıç ve bitiş frekansını, süreyi (1–999 s), doğrusal veya logaritmik modu ve kanalı seçip başlatın. Grafikteki nokta cihazdan okunan anlık frekanstır.
- **Darbe:** Genişliği ve periyodu ns, genliği Vpp olarak girin. Darbe CH1'den çıkar, ancak iki kanalın da frekansını değiştirir. Durdurmak eski frekansları geri getirmez.
- Sweep ve darbe aynı anda çalışmaz.
- Çıkışı Sinyal Kontrolü sekmesinden açın.

## Dalga Editörü

![Dalga Editörü](images/dalga-editoru.png)

- Grafiğe sol tuşla çizin veya A ve B sinyallerini toplama, çıkarma, çarpma, bölme, ortalama, minimum ya da maksimum ile birleştirin.
- **Canlı** açıkken sonuç kendiliğinden güncellenir. Cihaza hiçbir şey otomatik yazılmaz.
- Dosya biçimleri: `.mhswave`, CSV ve 2048 satırlık TXT.
- **Cihaza Yaz**, seçili Arb yuvasının (00–15) üzerine yazar. Önce onay ister, yazdıktan sonra geri okuyarak doğrular.
- Çıkışta kullanılan yuvaya yazmak için önce çıkışı kapatın.

## XY Çizim

![XY Çizim](images/xy-cizim.png)

Kaynak olarak hazır şekil, metin (en çok 32 karakter), görsel veya fareyle çizim seçilebilir.

1. Jeneratörün CH1 çıkışını osiloskobun CH1'ine, CH2 çıkışını CH2'sine bağlayın.
2. Osiloskopta XY modunu, DC kuplajı ve iki kanalda aynı V/div değerini seçin; Invert kapalı olsun.
3. 100 Hz ve 4 Vpp ile başlayın, **Çifti Yaz ve XY Hazırla**'ya basın.

> **Dikkat:** Bu işlem seçili iki Arb yuvasının üzerine yazar ve doğrulama bitince çıkışı otomatik açar.

Işın kapatılamadığı için ayrı harfler ve çizgiler arasında ince bağlantı çizgileri görünür. Sade çizimler, logolar ve kısa metinler en iyi sonucu verir.

![XY metin](images/xy-metin.png)

## Sorun Giderme

| Durum | Çözüm |
|---|---|
| COM portu görünmüyor | CH340 sürücüsünü ve USB kablosunu kontrol edip **Portları Tara**'ya basın. |
| Arb seçimi yavaş | Normaldir; cihaz dalgayı yüklerken yaklaşık 2 saniye yanıt vermez. |
| Arb grafiği yavaş doluyor | 2048 örneğin tamamını okumak yaklaşık 8 saniye sürer. |
| "Boş Yuva" yazıyor | Seçili yuvada kayıtlı dalga yok. |
| Sinyal ters görünüyor | Kanaldaki **Tersle** anahtarını ve osiloskobun Invert ayarını kontrol edin. |

Protokol ayrıntıları ve test kayıtları: [GELISTIRME.md](GELISTIRME.md)
