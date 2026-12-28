# MHS5200A Studio

[Türkçe](#türkçe) | [English](#english)

## Türkçe

MHS-5200A sinyal jeneratörleri için Windows kontrol programı: iki kanal kontrolü, sweep ve darbe, dalga editörü ve osiloskopta XY çizim. Arayüz Türkçe ve İngilizcedir.

![Sinyal Kontrolü](docs/images/sinyal-kontrolu.png)

| Sweep ve Darbe | Dalga Editörü |
|:---:|:---:|
| ![Sweep ve Darbe](docs/images/sweep-darbe.png) | ![Dalga Editörü](docs/images/dalga-editoru.png) |
| **XY Çizim** | **XY Metin** |
| ![XY Çizim](docs/images/xy-cizim.png) | ![XY Metin](docs/images/xy-metin.png) |

**Kurulum:** [Releases](https://github.com/firatdeveci/MHS5200A-Studio/releases) sayfasından `MHS-5200A.exe` dosyasını indirip çalıştırın. Windows x64 ve CH340 sürücüsü gerekir.

**Belgeler:** [Yardım](docs/YARDIM.md) · [Geliştirme notları](docs/GELISTIRME.md)

**Derleme** (.NET 10 SDK): `dotnet build -c Release`

## English

Windows control software for MHS-5200A signal generators: dual-channel control, sweep and pulse, waveform editor and XY drawing on an oscilloscope. The interface is available in Turkish and English.

![Signal Control](docs/images/en/signal-control.png)

| Sweep and Pulse | Waveform Editor |
|:---:|:---:|
| ![Sweep and Pulse](docs/images/en/sweep-pulse.png) | ![Waveform Editor](docs/images/en/waveform-editor.png) |
| **XY Drawing** | **XY Text** |
| ![XY Drawing](docs/images/en/xy-drawing.png) | ![XY Text](docs/images/en/xy-text.png) |

**Install:** Download `MHS-5200A.exe` from [Releases](https://github.com/firatdeveci/MHS5200A-Studio/releases) and run it. Requires Windows x64 and the CH340 driver. The program starts in Turkish; select English from the list at the top.

**Docs:** [Help](docs/HELP.md) · [Development notes (Turkish)](docs/GELISTIRME.md)

**Build** (.NET 10 SDK): `dotnet build -c Release`

## Kaynaklar / References

[go-mhs5200a](https://github.com/peterska/go-mhs5200a) · [wd5gnr/mhs5200a](https://github.com/wd5gnr/mhs5200a) · [Protocol description (PDF)](https://doku.floriantales.fr/_media/electronique/materiel/instrumentation/mhs5200_frequency_generator/mhs5200a_protocol_description.pdf)
