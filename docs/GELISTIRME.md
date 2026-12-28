# Geliştirme Notları

Bu dosya geliştirme sürecinde tutulan ayrıntılı kayıttır; sonraki bölümler öncekilerin yerini alabilir. Kullanım için [YARDIM.md](YARDIM.md) dosyasına bakın.

## Genel
C# / WPF / .NET 10 masaüstü arayüzü. Proje: MHS5200A.Studio.csproj.
Çalıştırma: Calistir.cmd. COM4'e bağlanarak başlatma: CihazaBaglan.cmd.
Son kullanıcı: MHS-5200A.exe dosyasını çift tıklayın. Tek EXE dağıtımı .NET/WPF çalışma ortamını içerir; yanına DLL gerekmez. Standart geliştirici derlemesi: dotnet build -c Release.

## Anlık ayar
Frekans, genlik, duty, offset ve faz klavyeyle veya kutu üzerindeki fare tekerleğiyle ayarlanır.
Geçerli klavye girişi son tuştan 50 ms sonra gönderilir; Enter hemen gönderir. Tekerlek 1 ms zamanlayıcıyla sıraya alınır. Bu süreler toplam cihaz tepki süresi değildir.
Tekerlek seçili rakamın/imlecin sağındaki rakamın basamağını değiştirir; odak yoksa son rakamı kullanır. Ctrl bir ondalık daha hassas, Shift bir ondalık daha kaba değiştirir. Seçili basamak elde ve geri okumada korunur. Offset tam yüzde kalır.
Adım seçicisi ve Uygula düğmesi yoktur. Hızlı değişikliklerde son değer korunur; geri okuma yeni yazılan metni ezmez.
Dalga, zayıflatma ve invert doğrudan uygulanır. -20 dB genliği 10'a böler; 0 dB'ye dönüş 10 ile çarpar.

## Faz ve grafik
Faz, Kanal Seçimi anahtarının yanındadır. Faz kutusuna odaklanınca iki grafikte CH1 turkuaz, CH2 mor olarak üst üste çizilir. Odak ayrılınca her grafik kendi kanalını gösterir.
Faz yazılırken karşılaştırma hemen güncellenir. Grafikler hesaplanmış önizlemedir; elektriksel ölçüm değildir.
Grafik altında yalnızca Zaman ve Volt ölçeği bulunur; bu ayarlar donanıma komut göndermez. İçeride sabit 1024 nokta kullanılır.
Varsayılan 2 ms ve ±12 V; frekans dalga sayısını, genlik yüksekliği değiştirir. Auto volt ölçeğinde yükseklik otomatik ölçeklenir.
Önizleme offseti yarı tepe-tepe genliğin yüzdesi olarak uygular. Duty kare dalga biçiminde gösterilir.
Seçili Arb yuvasının gerçek örnekleri cihazdan okunarak çizilir; veri yoksa varsayılan bir dalga gösterilmez. Yüksek frekansta Zaman penceresini küçültün.

## Çıkış ve bağlantı
Çıkış ortaktır. Seçili CH1/CH2 düğmesi bağımsız çıkış anahtarı değildir.
Power Out, opsiyonel güç amplifikatörü varsa onun çıkışını açar/kapatır; ana güç düğmesi değildir. Komutun cevap vermesi modülün fiziksel olarak bulunduğunu kanıtlamaz.
Komut gönderilirken diğer düğmeler pasif yapılmaz. Durumu değişmeyen anahtarın rengi yeniden atanmaz. Aynı anahtarda işlem sürerken tekrar tıklama ek komut oluşturmaz.
Bağlantı portu ve tarama bağlıyken kilitlidir. RTS/CTS seçeneği kaldırılmıştır; bağlantı her zaman Handshake.None kullanır. COM4 / USB-SERIAL CH340 / 57600 / 8N1 / RTS-CTS kapalı ile bağlantı doğrulanmıştır.
Bağlantı sırasında yalnızca mevcut cihaz ayarları okunur; varsayılan ayarlar gönderilmez. Uygulamayı kapatmak veya bağlantıyı kesmek çıkış durumunu değiştirmez.
Alt durum çubuğunda COM portu, cihaz kimliği ve işlem sonucu gösterilir. Kimlik yanıtındaki A harfine kadar olan bölüm model, sonrasındaki bölüm seri numarasıdır: 5212A1234567 → Model 5212A, Seri No 1234567.
Günlük düğmesi sağ alttadır; yeni pencere açmadan sağ yan paneli açıp kapatır. Son 500 mesaj yalnızca bellekte tutulur; dosya yazılmaz. Günlük kapalıyken günlük için UI işi yapılmaz; açıkken en çok 100 ms'de bir yenilenir.

## Sınırlar
Profil açma ve kaydetme özelliği kaldırılmıştır.
Sinyal Kontrolü, Sweep & Darbe, Dalga Editörü ve XY Çizim kullanılabilir. Ölçüm sekmesi kaldırıldı. Ayrı Power out Amplitude komutu doğrulanmadı.
25 MHz yazılım sınırı cihaz varyantına göre daha düşük olabilir; cihazın geri okuduğu değer farklıysa hata gösterilir.
İşlem ortasında hata olursa bazı ayarlar uygulanmış olabilir. Uygulama güncel durumu okumayı dener; okuyamazsa bağlantıyı keser.

## Doğrulama
70 arayüz/grafik/protokol testi: doğrudan giriş, tekerlek, sıra, ölçekler, faz odağı, iki kanal karşılaştırması ve anahtarın sabit görünümü.
Önceki donanım testlerinde 19 komut aynı değerle yazılıp geri okunmuştur. Anlık giriş +0,01 Hz, tekerlek +1 Hz ile doğrulanmış; cihaz başlangıç durumuna geri alınmıştır.
Bu sürümün arayüzü 1100x720 boyutunda kaydırmasız olarak görsel kontrol edildi.

## Kaynaklar
https://github.com/peterska/go-mhs5200a
https://github.com/wd5gnr/mhs5200a
https://doku.floriantales.fr/_media/electronique/materiel/instrumentation/mhs5200_frequency_generator/mhs5200a_protocol_description.pdf

## Son anahtar düzeni
Açık/kapalı yazıları kaldırıldı. Anahtarlar sabit genişlik/yükseklikte; açık yeşil, kapalı kırmızı. CH1/CH2 seçimi tıklanabilir veya sürüklenebilir, turkuaz/mor renkli sabit boyutlu bir anahtardır.
Aç/kapa, kanal seçimi ve faz komutları artık tüm cihaz ayarlarını tekrar okumaz: bir yazma ve yalnızca ilgili durum için bir geri okuma yapılır. Arayüz tıklamayı hemen gösterir; doğrulama başarısız olursa gerçek duruma döner.
Cihazdan Yenile, cihazın ön panelinde değiştirilmiş değerleri uygulamaya tekrar okur.
Y ekseni yazılarına soldan 16 piksel boşluk verildi; çizim alanı soldan 68 pikselde başlar.



Günlük yan panelindeki Temizle düğmesi bellekteki kayıtları ve görünür listeyi temizler; yeni haberleşme mesajları gelmeye devam eder. CH1/CH2 anahtarının yanında Kanal Seçimi etiketi vardır.


## Kanal Anahtarları ve Hazır Faz
−20 dB ve Tersle, Çıkış ile aynı sabit boyutlu yeşil/kırmızı anahtarları kullanır. −20 dB genlik ölçeklemesi korunur.
Faz, Kanal Seçimi yanında hem sayı/tekerlek ile hem 0°, 90°, 180°, 270° hazır düğmeleriyle ayarlanabilir. Hazır düğmeler doğrudan gönderir ve faz karşılaştırmasını açar. Yan günlük açıkken kanal/faz grubu birlikte ikinci satıra geçer.


## Cihazdan Arb Okuma
Eski programın Read düğmesinin trafiği COM11/COM12 üzerinden izlenerek :b00…:b0F komutları doğrulandı. :bXY içindeki X yuva (0–F), Y parça (0–F); her iki hex basamak büyük harftir. Küçük f bu cihazda yanlış parça döndürebildiği için kullanılmaz.
Her yanıt komut başlığı + virgülle ayrılmış 128 adet 0–4095 değerden oluşur. 16 parça, 2048 örnek oluşturur; nominal sıfır 2048'dir. Başlık, örnek sayısı ve aralık doğrulanır. Her doğrulanan parça ayrı yayınlanır; henüz okunmayan alanlar boşluk olarak gösterilir. Tamamlanmayan aktarım tamamlanmış veri olarak kullanılmaz.
Bu cihazın :r2w10 yanıtı, eski yazılımda Arb00 seçimiyle eşleştirildi. 10–1F hex kodları Arb 0–15'e dönüştürülür; eski 32–47 ve 100–115 yanıtları da desteklenir.
Bağlantı ve dalga seçimi tam Arb okumasını beklemez. Seçili yuva arka planda parça parça okunur; ilk 128 örnek gerçek cihazda yaklaşık 0,52 saniyede grafiğe ulaştı. Tam okuma yaklaşık 8,2 saniyedir; firmware örnekleri yaklaşık 500 ms/128 örnek hızında gönderir. Aynı yuva için frekans/genlik/faz değiştirildiğinde önbellek kullanılır. Cihazdan Yenile seçili yuvayı tekrar okur.
Arb çizimi gerçek örnekleri periyodik olarak kullanır; genlik, offset, tersleme ve faz bunlara uygulanır. Faz karşılaştırmasında Arb dalgası da gösterilir. Dalga verisi cihazdan gelse de grafik elektriksel çıkış ölçümü değildir.
Donanım doğrulaması: Arb 0, 2048 örnek, minimum 2048, maksimum 4095. Okuma öncesi ve sonrası tüm kanal/çıkış/faz ayarlarının aynı kaldığı doğrulandı. Arb belleğine yazılmadı.


## Arb Bağlantı ve Hız Düzeltmesi
Arb seçimi sırasında cihazın yaklaşık 1,95 saniye yanıt vermediği ölçüldü. Önceki 1,8 saniye zaman aşımı yerine Arb hazır yanıtı 4,5 saniye toleransla doğrulanır. Geç gelen, ilgisiz yanıtlar sonraki komutun cevabı sayılmaz.
Veri okuması artık ana işlem kilidini tutmaz. Seri port kilidi her 128 örnekten sonra bırakılır; araya diğer cihaz komutları girebilir. Aynı yuvanın eşzamanlı okuma istekleri tek aktarımda birleştirilir. Arb okuma hatası tek başına cihaz bağlantısını kapatmaz.
İlk parçalar periyodun farklı bölgelerinden alınır (0,8,4,12,…); okunmamış bölgeler çizilmez. Tamamlanan veri önbellekte tutulur. Cihazdan Yenile okumayı arka planda tekrar başlatır.
Gerçek cihaz testi: bağlantı 494 ms, ilk örnekler 518 ms, aktarım sürerken kontrol komutu 27 ms, önbellek erişimi 0,05 ms. Arb 0 seçimi bağlantıyı koparmadı; test sonunda tüm ayarlar geri yüklendi. Bu değerler ölçüm oturumuna aittir, sabit süre garantisi değildir.


## Arb 1–15 ve Boş Bellek
Arb 1–15'in tamamı gerçek cihazdan 16 parça × 128 örnek olarak okundu. Her yuvada 2048 adet q535 geldi; cihazın dört karakterlik sayı biçiminde bu, 65535 / 0xFFFF boş EEPROM sözcüğüdür (ilk karakter: '0' + 65 = 'q', kalan basamaklar 535). Eski programın Arb 1 için gönderdiği :b10, :b11… komutları ayrıca yakalanarak adresleme doğrulandı.
Okuyucu artık q535 ve normal 65535 cevabını boş bellek olarak kabul eder. Bunlar 12 bit dalga örneğine çevrilmez veya sıfır/sinüsle doldurulmaz. Tamamı boş yuvada grafik Boş Yuva / Kayıtlı dalga yok (0xFFFF) gösterir. Kısmen boş yuvada yalnızca geçerli örnekler çizilir.
Boş yuva da tamamen okunup önbelleğe alınır; okuma hatası ve yeniden deneme döngüsü oluşmaz. Bu incelemede Arb belleğine herhangi bir dalga yazılmadı.


## Sweep ve Darbe
Çıkış, Takip, Power Out, Kanal Seçimi ve Faz yalnızca Sinyal Kontrolü sekmesindedir.
İkinci sekme: başlangıç/bitiş frekansı, 1–999 saniye, doğrusal/logaritmik mod, CH1/CH2 ve başlat/durdur. Sekmeye girerken sadece durum okunur. Değer girişi önizlemeyi günceller; işlemler Başlat ile çalışır.
Darbe üretimi eski programdan yakalanan :s1w1, :s1d999, :s1o200, :s1y1, :s1a…, :s1f…, :s2f…, :scb1 dizisini kullanır. CH1 frekansı 1e9/genişlik(ns), CH2 frekansı 1e9/periyot(ns). :scb0 durdurur. Darbe modu her iki kanalın frekansını değiştirir; durdurmak bu ayarları geri almaz. Ortak çıkış anahtarları otomatik değiştirilmez. Grafikler ayar önizlemesidir, ölçüm değildir.
Sweep ve darbe birbirini kilitler. Gerçek COM4 testi sweep/darbe başlangıç ve duruşunu geri okuyarak doğruladı, test sonunda kanal ve çıkış ayarları geri yüklendi.

### Sweep Firmware Yan Etkisi Düzeltmesi
Gerçek cihazda :s8b1 başlatır, :s8b0 durdurur. Üretici metnindeki ters açıklama bu cihaz için doğru değildir. :r1t, :r7b, :r1y/w/a/o/d gibi ayar okumalarının :r8b durumunu 0 yapıp taramayı durdurduğu ham seri trafikte doğrulandı. Başlatma sonrası tam ayar yenilemesi yerine çalışma sırasında sadece :r8b, :r1f, :r2f, :r1b, :r2b sorgulanır; kalan alanlar doğrulanmış önbellekten gelir. Çalışırken sekmeye giriş süre/mod sorgularını tekrarlamaz. Arb okuması ve taramayı bozacak ayar değişiklikleri çalışma sırasında engellenir. Gerçek testte ardışık frekans örnekleri 379, 523, 658, 802, 937, 163 Hz olarak değişti; durdurma ve ayar geri yükleme doğrulandı.
Sweep başlığında Anlık Frekans, seçilen kanalın :r1f/:r2f değeri ve :r8b durumuyla 200 ms aralıkla güncellenir. Tek bir okuma sürerken yenisi başlatılmaz; sekmeden çıkarken, bağlantı kesildiğinde ve durdurulduğunda zamanlayıcı durur. Bu değer cihazın bildirdiği frekanstır; bağımsız elektriksel ölçüm değildir.

### Sweep Noktası ve Hızlı Okuma
Anlık frekans artık sweep eğrisi üzerinde beyaz kenarlı turkuaz nokta ve dikey kılavuzla gösterilir. Doğrusal, logaritmik ve azalan taramalar için noktanın zaman/frekans konumu hesaplanır; aralık dışındaki veri çizilmez. Durma/bağlantı kesilmesi/okuma hatası noktayı kaldırır.
Önceki 200 ms yerine zamanlayıcının hedef aralığı 10 ms. Seri sorgular üst üste binmez; yanıt sürerken yeni istek atlanır. Frekans tek :r1f/:r2f komutuyla okunur, :r8b kontrolü yaklaşık 250 ms aralıkla yapılır. Gerçek cihazda 100 sorguda ortalama 25,6 ms yanıt/okuma aralığı ölçüldü (önceki iki sorgulu düzen 45,2 ms). Bu cihazda her 10 ms için yeni yanıt garantisi yoktur; arayüz ve seri kuyruk yükü gerçek süreyi artırabilir. 88 test geçti, canlı testte sweep sürdü ve ayarlar geri yüklendi.

### Parametreye Bağlı Darbe Grafiği
Darbe önizlemesi ayrı PulsePreview bileşeninde genişlik(ns), periyot(ns) ve genlik(V) değerlerinden zaman-volt noktaları üretilerek çizilir. X ekseni üç periyodu kapsar, ns/µs/ms/s birimi otomatik seçilir. Y ekseni 0–20 V sabittir; genlik değişimi sinyal yüksekliğini değiştirir. Sıfır genlik sıfır volt çizgisidir. Genişlik/periyot değişiminde pulse kenarları ve zaman etiketleri güncellenir. Geçersiz girişte önceki sinyal temizlenir. Bu parametrelerden hesaplanan ideal önizlemedir, elektriksel ölçüm değildir. Toplam 91 test geçti.


### Son Voltaj Ölçeği
CH1/CH2 grafiklerinin varsayılanı ve en büyük voltaj ölçeği ±12 V; darbe grafiği de −12…+12 V. Genlik girişleri Vpp olarak 0–20 Vpp (−20 dB: 0–2 Vpp) ile sınırlıdır; 20 Vpp sıfır offsetli sinyalde ±10 V tepedir. Darbe önizlemesi de Vpp değerini ±A/2 olarak gösterir. Diğer sayısal girişlere yeni sınırlama eklenmedi. 92 test geçti.


## Dalga Editörü
Üçüncü sekme 2048 örneği normalize −1…+1 ekseninde gösterir; cihazın 12 bit değerleri 0–4095'tir. Bu bir periyodun şeklidir; çıkışın Vpp/frekans/offset ayarları ilk sekmede kalır.
- Grafikte sol tuşla çizim: arada atlanan örnekler doğrusal doldurulur. Geri Al/İleri Al bir fare hareketini tek adım olarak işler; 40 adım saklanır.
- Sinüs, kare, üçgen, iki testere ve sıfır hazır dalgası; çarpan/normalize offset, periyodik faz kaydırma, aynalama, tersleme ve normalize etme.
- Dosya Aç/Kaydet: .mhswave JSON (Format MHS5200A.Waveform, Version 1, 2048 ham örnek), kayıpsız CSV (Index;Normalized;Raw); ayrıca 2048 satırlı normalize veya ham TXT. Tek sütunda Raw/Normalized başlığı birimi açıkça seçer. Yanlış uzunluk ve aralıklar reddedilir.
- Arb 00–15 Cihazdan Oku: boş/kısmen boş EEPROM mevcut çizimin üzerine yazılmaz.
- Cihaza Yaz: açıkça seçilen yuva kullanıcı onayıyla değiştirilir. :aXY + virgüllü 128 adet ham örnek, 16 parça; X ve Y büyük hex. Sonra :bXY ile 2048 örneğin tamamı karşılaştırılır. Eşleşmeyen yazım başarılı gösterilmez; kısmi yazım uyarısı ve önbellek temizliği vardır. Aynı yuvaya eşzamanlı okuma/yazma engellenir.
- Çıkışta kullanılan yuvaya yazmak için ilk sekmeden Çıkış kapatılmalıdır. Sweep/darbe çalışırken belleğe yazılmaz. Çıkış anahtarı otomatik değiştirilmez.
- Okunan/doğrulanmış yuva alttan CH1 veya CH2 üzerinde seçilebilir; bu ayrı bir işlemdir.
Doğrulama: 112 otomatik test geçti. Dosya/çizim/dönüşüm ve protokol yazma/geri okuma testleri sahte seri taşıyıcıyla yapıldı. Gerçek COM4 cihazından Arb 0 editöre 2048 örnek olarak birebir okundu; kanal/çıkış/faz ayarları aynı kaldı. Donanım belleğine test amacıyla yazılmadı.

### İki Sinyalli Matematik ve Düzenlenmiş Araçlar
Editörün solunda Sinyal A ve Sinyal B ayrı önizlemelerle hazırlanır: sinüs, kare, üçgen, iki testere, tam/yarım dalga sinüs, kosinüs ve sıfır. Her kaynak için periyot sayısı, çarpan, normalize offset ve faz ayarlanabilir. Editörden Al, mevcut 2048 örneği ilgili kaynağa kopyalar ve parametrelerini birim dönüşüme sıfırlar; böylece farklı Arb yuvaları/dosyalar da A/B olarak hazırlanabilir.
Sonuç alanındaki A+B, A−B, A×B, A÷B, Ortalama, Minimum veya Maksimum seçildikten sonra Sonucu Oluştur basılır. Sonuç düzenlenebilir belgeye tek geri-al adımıyla girer. Kaynaklar korunur. Taşanı Normalize Et açıksa tepe 1'i aştığında şekil korunarak ölçeklenir; kapalıysa taşan örnekler kesilir ve sayısı gösterilir. Sıfıra bölme örnekleri 0 yapılır ve sayısı gösterilir. Bu işlemler cihaza veri göndermez.
Sağ araçlar genlik/offset, faz ve dönüşüm gruplarına ayrıldı. Aynala/Tersle ayrı sütunlarda, Normalize Et ayrı boşluklu satırda. 1100×720 görünümde kaydırmadan yerleşim kontrol edildi. 125 test geçti; çarpım/toplam/çıkarma/bölme, normalizasyon/kesme, faz/periyot ve editöre aktarma/geri alma doğrulandı.
Dalga Editörü kaynak grafiklerinin sütunu artık pencereyle orantılı büyür (210–370 px); kalan alanın büyük kısmı sonuç grafiğine ayrılır. 1100×720 ve 1920×1080 görünümleri kontrol edildi.

### CH1 Arb Seçiminde Sonraki Sorgunun Gecikmesi
CH1 :s1w100 komutunu ve :r1w10 yanıtını hemen onaylayabildiği halde yükleme nedeniyle sonraki :r2y sorgusu yaklaşık 1957 ms gecikebiliyor. İlk dalga sorgusuna uygulanan 4500 ms tek başına yeterli değildi; sonraki sorgu 1800 ms sınırına takılıp kurtarma sorgularının da yanıtlarını kaydırıyordu.
Arb seçimi süresince ACK ve izleyen durum okumaları 6000 ms tolerans kullanır. Başarılı tam durum okumasından sonra normal zaman aşımı geri gelir; sabit bekleme veya komut tekrarı eklenmedi. CH1 Arb seçimi sonraki CH2 sorgusunu geciktirse de bağlantı korunur. Gecikmiş ilgisiz yanıtlar başlık kontrolüyle atlanmaya devam eder.
128 test geçti. Gerçek cihazda editörden CH1 Arb 0 seçimi ve önceki Arb 2 durumuna geri dönüş bağlantı kopmadan doğrulandı; çıkış/takip/faz ve diğer kanal ayarları korundu. EEPROM'a yazılmadı.
Sinyal A/B kaynak parametreleri tekerlekle değişir: periyot 0,1; çarpan/offset 0,05; faz 1°. Ctrl ile 0,01 (faz 0,1°), Shift ile 10 kat adım. Önizleme hemen güncellenir, sayfa kaydırılmaz, kilitli kaynak değişmez. 131 test geçti.


## Basamaklı Tekerlek, Canlı Sonuç ve Sweep İzi
Sayısal alanlarda seçili basamağa göre ayar vardır: örneğin 1234,56 sayısının yüzler basamağı 100, son basamağı 0,01 değiştirir. Ctrl adımı 10'a böler; Shift 10 ile çarpar. Ondalık sıfırlar ve seçili basamak korunur. Frekans/genlik/duty/offset, ana faz, sweep/darbe ve editör kaynak/dönüşüm alanlarında kullanılır. Bu kural önceki sabit tekerlek adımlarının yerini alır.
Canlı A/B varsayılan olarak açıktır. Kaynak parametreleri, dalga türü, işlem veya normalizasyon değişince 30 ms birleştirmeyle sonuç otomatik hesaplanır; cihaza/belleğe otomatik yazılmaz. Seri değişiklikler 500 ms aralıkla geri-al gruplarına toplanır. Serbest çizime başlarken, dönüşüm/geri alma yaparken ve dosya/cihaz dalgası yüklenirken canlı mod kapanır; yeniden Canlı ile açılabilir. Kapalıyken Sonucu Oluştur kullanılabilir. Kaydet/yaz/seç öncesi bekleyen canlı sonuç tamamlanır.
Sweep eğrisinin geçilen bölümü turkuaz kalın iz, kalan bölümü soluk çizgiyle gösterilir. İz, doğrusal/logaritmik ve artan/azalan taramada cihazın okunan frekansıyla ilerler. Tur sayacı bitiş bölgesinden başlangıç bölgesine gözlenen dönüşleri sayar; yeni taramada sıfırlanır, ↺ ile elle sıfırlanabilir. Sekme görünmezken geçen turlar tahmin edilmez; görünmeyen aradan dönüşte yalancı tur sayılmaz.
147 otomatik test geçti. Gerçek cihazda basamaklı +1 Hz değişiklik ve bir tamamlanan sweep turu doğrulandı; tüm cihaz ayarları test sonunda geri yüklendi. Küçük pencere görüntüleri kontrol edildi.


## Tek EXE Dağıtımı
Ana dağıtım: MHS-5200A.exe. Kaynak proje: MHS5200A-Studio. Proje klasöründeki EXE de aynı sürüme güncellenir. Windows x64 için bağımsız, sıkıştırılmış tek dosyadır; .NET kurulumu veya yanına DLL/JSON dosyası taşımak gerekmez. Sürücü (CH340) işletim sisteminde yine mevcut olmalıdır.
Yeniden üretme: dotnet publish -c Release -r win-x64 --self-contained true -p:PublishProfile=SingleExe -o bin\Release\SingleExe. Çıkan MHS5200A.Studio.exe dosyası MHS-5200A.exe adıyla dağıtılır. Sonraki kod değişikliklerinde bu yayın tekrar üretilip hem proje kökündeki hem ana klasöründeki EXE güncellenmelidir.
Properties\PublishProfiles\SingleExe.pubxml: SelfContained, PublishSingleFile, IncludeNativeLibrariesForSelfExtract ve gömülü hata ayıklama bilgisi. Yerel runtime bileşenlerini .NET kendisi geçici önbelleğine açar; kullanıcı ayrı dosya taşımaz. WPF nedeniyle trimming kapalıdır.
65.051.925 baytlık EXE yalnız başına ayrı klasöre kopyalandı; DOTNET_ROOT olmayan bir dizine yönlendirilerek 147 test ve WPF çizimi çalıştırıldı. Host izi self-contained çalışmayı doğruladı. Proje klasöründeki DLL'ler EXE'nin çalışması için gerekli değildir.


## Arb Polaritesi
Bu cihazda CH1 :rab1 (Tersle açık), CH2 :rbb0 olarak okundu. Pozitif normalize 0,5 örneği 3072 ham değerine doğru çevrilir; 4 Vpp / sıfır offsette normal polarite +1 V, Tersle açıkken −1 V önizlemesi üretir. Örnek dosyası/EEPROM kodlaması ters çevrilmedi.
Editörde Çizimle Aynı Polarite varsayılan açıktır. Arb yuvası hedef kanala seçilirken kanalın Tersle ayarı kapatılıp geri okunur. Kapalıysa mevcut Tersle ayarı korunur ve durum mesajı ters çıkış olacağını belirtir. Belleğe yazılan veri ve genlik/offset/faz/çıkış/diğer kanal ayarları değiştirilmez. Cihazda tersleme durumu okunamıyorsa bu koşul doğrulanamadan başarı gösterilmez.
Gerçek COM4 cihazında CH1 Arb 0 üzerinde eski Tersle açık durumu normal polariteye alındı; diğer tüm ayarlar aynı kaldı. EEPROM'a yazılmadı. 153 otomatik test geçti.
TekExeOlustur.ps1, tek EXE'yi -OutputDirectory ile verilen klasör içine ve proje köküne yayınlar. Gelecek geliştirmelerde bu yeni proje ve çıktı konumları kullanılmalıdır.


## XY Çizim
Dördüncü sekme kalp, palmiye, çember, yıldız, sonsuzluk, Lissajous, kelebek ve spiral üretir. X(t) ve Y(t) iki eşit uzunluklu 2048 örnekli Arb dalgasıdır. Kapalı çizim yolu eşit yol uzunluklarına göre örneklenir; dönme, ayna ve boyut oranları birlikte uygulanır. Palmiye yaprakları/gövdesi sürekli bir yoldur, damarlar aynı yol üzerinden geri izlenir. Z/kalem kaldırma yoktur.
Varsayılan eşleme Arb 00 → CH1/X, Arb 01 → CH2/Y; birbirinden farklı başka yuvalar seçilebilir. Önizleme ve minik X/Y dalgaları yazmadan önce görünür. Bu, hesaplanan ideal önizlemedir; skop ölçümü değildir.
Çifti Yaz ve XY Hazırla, seçilen iki kaydın üzerine yazmadan önce açık onay ister. Çıkışı kapatır, Takip kapatılır, her iki yuva yazılıp 4096 örneğin tamamı geri okunarak doğrulanır. CH1/CH2 aynı tekrar hızı ve Vpp, offset 0, zayıflatma kapalı, tersleme kapalı ve faz 0° ile ayarlanır. Yeni verinin DAC RAM'ine girmesi için zaten seçili olan Arb yuvaları da yeniden seçilir. Çıkış kapalı bırakılır; kullanıcı ilk sekmeden açar.
Yalnızca Hız / Genlik Uygula, hazırlanan çift üzerindeki hız/genlik ayarlarını bellek yazmadan değiştirir ve fazı yeniden 0° yapar; mevcut çıkış durumunu korur. Şekil/yön/boyut/yuva değişince yeniden çift yazmak gerekir. Aktif sweep veya darbe varken XY hazırlığı yapılmaz. Başarısız yazımda çıkışı kapalı bırakır; kısmi yazım ihtimali belirtilir.
Skop CH1'e jeneratör CH1, skop CH2'ye jeneratör CH2 bağlanır. Skop XY, X=CH1 / Y=CH2, DC kuplaj, aynı V/div/prob oranı ve skopta Invert kapalı seçilir. Başlangıç için 100 Hz tekrar / 4 Vpp uygundur; boyut %90 olduğundan koordinatlar tam ölçeğin %90'ını kullanır. Faz ve kanal senkronu çizim için gereklidir; skoptaki gerçek görüntü cihaz/ayarlarla doğrulanmalıdır.
175 otomatik test: bütün hazır yolların kapanması, aralıkları, aynalama/boyut, çift yazma ve geri okuma, ortak hız/faz/polarite ayarları, zorunlu yuva yeniden yükleme, kısmi yazımda kapalı çıkış ve bellek yazmadan hız/genlik değişimi doğrulandı. Yeni XY hazırlama trafiği sahte seri taşıyıcıyla test edildi; geliştirme sırasında cihazdaki Arb 0/1 kayıtlarına yazılmadı.

## Kendi Metnim ve Görsellerim
XY Çizim > Çizim Kaynağı: Kendi Yazım ile 1–32 karakter ve font seçilir; metin değiştikçe önizleme yenilenir. Görsel / Fotoğraf ile PNG, JPEG, BMP, GIF veya TIFF açılır ya da sekmeye dosya sürüklenir. İşlem tamamen yereldir. Siyah/beyaz çizimler otomatik Çizim moduna alınır; fotoğraflarda kenarlar çıkarılır. Eşik, detay sayısı ve çizim için ters renk seçeneği ayarlanabilir. Fotoğrafın renkleri/gri tonları skopa aktarılmaz; çizgi yolları oluşturulur. Sade çizim, logo, el yazısı ve kısa metin daha iyi sonuç verir.
Önizleme gönderilecek gerçek 2048 X/Y örneğini gösterir. Z/kalem kaldırma olmadığı için ayrı harfler ve çizgiler arasında geçiş çizgileri görünür. Metin/görsel seçmek veya ayar değiştirmek cihaza yazmaz; mevcut Çifti Yaz ve XY Hazırla onayıyla iki seçilen Arb yuvasına aktarılır. Önceki hazır şekiller korunur.
187 otomatik test geçti; metin geometrisi, yol birleştirme, çizim/fotoğraf çizgileri, şeffaf görsel, dosya kilidinin bırakılması ve mevcut cihaz protokolü sahte taşıyıcıyla doğrulandı. Bu geliştirmede gerçek cihazın Arb belleğine yazılmadı.

## XY Fareyle Çizim
Çizim Kaynağı > Fareyle Çiz seçildiğinde grafiğin kare alanında sol tuş basılı tutularak çizilir. Tuş bırakıldığında çizgi eklenir ve gerçek 2048 X/Y örneği güncellenir. Geri Al son çizgiyi, Temizle tüm fare çizimini kaldırır. Kaynak değiştirilirken çizim saklanır. Çizim konumu korunur; Boyut %100 ve Dönüş 0 ile kalem konumları doğrudan koordinatlara karşılık gelir. Ayrı hatlar arasında görünür geçiş vardır. Fare hareketleri otomatik cihaz/bellek yazımı yapmaz; aktarım mevcut Çifti Yaz ve XY Hazırla ile yapılır.

## XY Yükleme Sonunda Çıkış
Güncel davranış: XY hazırlığı sırasında çıkış kapatılır; iki yuva tamamen yazılıp geri okuma ile doğrulandıktan ve kanallar ayarlandıktan sonra çıkış otomatik açılır ve durumu doğrulanır. Onay penceresi bu davranışı açıkça belirtir. Hata olursa kapatma denenir; başarı gösterilmez. Bu, önceki bölümlerdeki çıkışın kapalı bırakılması davranışının yerini alır. 193 otomatik test içinde açma komutunun bellek ve kanal işlemlerinden sonra gönderildiği ve yazma hatasında gönderilmediği doğrulandı.
Fare çizim araçları arasındaki boşluklar artırıldı, dar alanda satır kaydırma eklendi; font ve görsel seçenekleri genişletildi.

## XY Bağlantı Yolu İyileştirmesi
Metin, görsel ve fare çizimindeki ayrı hatlar en yakın kenar noktalarıyla bir minimum bağlantı ağacı üzerinden birleştirilir. Gerçek kesişimler bağlantı noktası olarak kullanılır; bağlantı çizgi segmentinin ortasındaysa buraya nokta eklenir. Alt çizime gidiş/dönüş aynı köprüden, ana hat üzerindeki ilerleme mevcut çizgi boyunca yapılır. Önceki son başlangıç noktasından diğer harfe ve ardından başlangıç noktaları arasında çapraz dönüş davranışı kaldırıldı. Z kapatma olmadığından kopuk hatlar arasında kısa köprüler görünür; tamamen kaldırılmaz. 195 test içinde kenar ortasından en kısa bağlantı, aynı köprüden dönüş ve kesişim noktasını kullanma doğrulandı.

## Arb Tersle Bağlantı Düzeltmesi
Arb seçili kanalda tersleme değiştirilirken DAC yeniden yükleme gecikmesi için dalga seçimindeki 6000 ms tolerans hem komut onayında hem ardından gelen doğrulama sorgularında uygulanır. Başarılı tam geri okumadan sonra normal zaman aşımına dönülür. Yalnızca ilgili :sab / :sbb tersleme komutu yazılır; Arb EEPROM, dalga türü, genlik, çıkış ve diğer kanal değiştirilmez. 201 otomatik test içinde iki kanalda gecikmiş tersleme onayı, gecikmiş diğer kanal sorgusu, geri kapatma ve ayarların korunması sahte seri taşıyıcıyla doğrulandı. Bu hata düzeltmesinde gerçek cihaz belleğine yazılmadı.

## Türkçe / English Dil Seçimi
Üst bağlantı bölümündeki Türkçe / English listesinden dil anında değiştirilir. Sekmeler, araçlar, dalga/şekil açılır listeleri, grafik başlıkları, açıklamalar, cihaz durumları, hata ve yazma onay metinleri çevrilir. Dil değişimi cihaz bağlantısını kapatmaz ve komut göndermez; sayısal girişler, seçili dalgalar, düzenleyici çizimleri ve Arb verileri korunur. Ham seri günlük içeriği ve kullanıcının metin/görsel verisi çevrilmez. Sayı biçimi işletim sistemi ayarını korur.
Dil tercihi %LOCALAPPDATA%\MHS5200A-Studio\language.txt içinde saklanır; ilk açılışta Türkçe kullanılır. EXE yanında dil dosyası taşıma gerekmez; çeviri kataloğu uygulamaya gömülüdür. Son seçilen dil bir sonraki açılışta kullanılır.
225 otomatik test: mevcut 201 kontrolün yanında dört sekmede İngilizce görünüm, Türkçeye geri dönüş, giriş/seçim koruması, anlık durum/hata çevirisi, seri komutların korunması ve tercih kaydı doğrulandı. İngilizce arayüz 1100×720 boyutta dört sekmede görsel olarak incelendi. Bu geliştirme sırasında cihaz belleğine yazılmadı.

## XY Ortak Çıkış Düğmesi
XY sağ panelinde hız/genlik düğmesinin altında Çıkışı Aktif Et / Çıkışı Pasif Et düğmesi vardır. İlk sekmedeki Çıkış anahtarıyla aynı :s1b durumunu kontrol eder; :r1b geri okuması doğrulanınca her iki kontrol aynı cihaz durumu üzerinden güncellenir. Açıkken yeşil, kapalıyken kırmızıdır; bağlantı yokken veya XY yüklemesi sırasında devre dışıdır. Düğme Arb belleğine yazmaz. Yükleme sonundaki otomatik açma davranışı korunur. Türkçe ve İngilizce metinler eklendi; küçük pencere yerleşimi kontrol edildi.
230 otomatik test: XY'den açma/kapatma, ilk sekmedeki durumun XY'ye aktarılması, yalnızca ortak çıkış komutu/geri okuması, bağlantısız durumda komut gönderilmemesi ve önceki dil/cihaz kontrolleri geçti. Donanım belleğine yazılmadı.

XY çıkış düğmesinin renkleri eylemi belirtir: Çıkışı Aktif Et yeşil, Çıkışı Pasif Et kırmızı. İlk sekmedeki durum anahtarıyla senkronizasyon korunur.
