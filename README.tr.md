# Mikrofon Seçici

[English](README.md) | **Türkçe**

Windows için küçük bir program. Bildirim alanında, saatin yanında iki simge olarak durur: mavi mikrofon ve yeşil hoparlör. Tıklayınca aygıtlar listelenir, seçtiğin Windows'un varsayılanı olur. Hoparlör menüsünde ses kaydırıcısı da var.

SteelSeries Sonar gibi sanal ses yazılımları varsayılan mikrofonu kendine çektiğinde, kulaklık takılı değilken mikrofon çalışmaz. Bu program o sorunu çözmek için yazıldı.

## Özellikler

### Hoparlör simgesi (yeşil)

- **Ses kaydırıcısı:** Tıkla, sürükle ya da üzerinde fare tekerleğini çevir. Ses kapalıysa kendiliğinden açılır.
- **Sesi kapat:** Tek tıkla sessize alır, yine tıklayınca açar.
- **Hoparlör seç:** Seçtiğini Windows'un varsayılan ve iletişim hoparlörü yapar.
- **Seçimi koru:** Mikrofondaki gibi; başka bir program hoparlörü değiştirirse geri alır. Mikrofonunkinden ayrı açılıp kapanır.

### Mikrofon simgesi (mavi)

- **Mikrofon seç:** Takılı mikrofonları listeler, seçtiğini Windows'un varsayılan ve iletişim mikrofonu yapar.
- **Seçimi koru:** Başka bir program varsayılan mikrofonu değiştirirse 3 saniye içinde geri alır. Seçilen mikrofon takılı değilse dokunmaz.
- **PUBG için mikrofon:** PUBG'ye (`TslGame.exe`) ayrı bir mikrofon atar. Oyun her açıldığında otomatik uygular.
- **Açık uygulamaya mikrofon ata:** Pencereli herhangi bir uygulamaya (Discord, tarayıcı vb.) ayrı mikrofon atar. Windows 11'deki *Ses karıştırıcı → uygulama → Giriş aygıtı* ayarının aynısı.
- **Tüm uygulama atamalarını sıfırla:** Windows'un Ses karıştırıcısındaki "Sıfırla" düğmesiyle aynı.
- **Windows açılışında başlat:** Windows'a girişte program kendiliğinden başlar. Tek tıkla açılır ya da kapanır.

## Kurulum

1. [Sürümler (Releases)](../../releases) sayfasından `MikrofonSecici.exe`'yi indir ve kalıcı bir klasöre koy.
2. Çift tıklayıp çalıştır. Simgeler saatin yanında çıkar; görünmüyorsa `^` okuna bak, oradan saatin yanına sürükleyebilirsin.
3. Windows açılışında kendiliğinden başlasın istiyorsan mikrofon simgesine tıkla ve **Windows açılışında başlat**'ı işaretle. Kapatmak için yine tıkla.

   Kullanıcının kendi `Run` kaydını kullanır, yönetici izni gerekmez. Betikten: `MikrofonSecici.exe --baslangic ac` (aç) ya da `--baslangic kapat` (kapat).

## Performans

Çok hafif. 20 çekirdekli bir dizüstünde, bildirim alanında beklerken ölçüldü:

- **İşlemci:** makinenin %0,01'inin çok altında (iki simgeyle, 30 saniyede yaklaşık 31 ms işlemci süresi).
- **Bellek:** yaklaşık 31 MB özel (çoğu .NET çalışma ortamı).
- **Windows kaynakları (handle):** sabit (~333); ses ve süreç nesneleri iş biter bitmez bırakılır.
- **Menü açılışı:** hoparlör menüsü 8 aygıtla yaklaşık 40–70 ms.
- Ses durumunu 3 saniyede bir kontrol eder; mikrofonu dinlemez, ses işlemez.

## Kaynaktan derleme

Ek bir şey kurmaya gerek yok. Windows'un içindeki .NET Framework derleyicisi yeter:

```
derle.cmd
```

## Bilinen sınırlar

- Uygulamaya özel mikrofon atama, Windows'un belgelenmemiş bir arayüzünü kullanır (EarTrumpet gibi programlar da bunu kullanır). Windows 10 21H2 ve sonrası gerekir; ileride bir Windows güncellemesiyle bozulabilir.
- Windows tek bir uygulamanın atamasını kaldırmayı reddediyor; yalnız hepsini birden sıfırlamak mümkün.
- Bazı oyunlar ve uygulamalar mikrofonu yalnız açılırken seçer; değişiklikten sonra yeniden başlatmak gerekebilir.
- Program yalnız Windows'un ses ayarlarını değiştirir, oyunların belleğine ya da dosyalarına dokunmaz.

Ayarlar exe'nin yanındaki `ayarlar.txt` dosyasında tutulur.

## Lisans

MIT. Ayrıntılar için [LICENSE](LICENSE) dosyasına bak.
