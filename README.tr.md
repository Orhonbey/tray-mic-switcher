# Mikrofon Seçici

[English](README.md) | **Türkçe**

Windows için küçük bir program. Bildirim alanında, saatin yanında durur. Tıklayınca mikrofonlar listelenir, seçtiğin mikrofon Windows'un varsayılanı olur.

SteelSeries Sonar gibi sanal ses yazılımları varsayılan mikrofonu kendine çektiğinde, kulaklık takılı değilken mikrofon çalışmaz. Bu program o sorunu çözmek için yazıldı.

## Özellikler

- **Mikrofon seç:** Takılı mikrofonları listeler, seçtiğini Windows'un varsayılan ve iletişim mikrofonu yapar.
- **Seçimi koru:** Başka bir program varsayılan mikrofonu değiştirirse 3 saniye içinde geri alır. Seçilen mikrofon takılı değilse dokunmaz.
- **PUBG için mikrofon:** PUBG'ye (`TslGame.exe`) ayrı bir mikrofon atar. Oyun her açıldığında otomatik uygular.
- **Açık uygulamaya mikrofon ata:** Pencereli herhangi bir uygulamaya (Discord, tarayıcı vb.) ayrı mikrofon atar. Windows 11'deki *Ses karıştırıcı → uygulama → Giriş aygıtı* ayarının aynısı.
- **Tüm uygulama atamalarını sıfırla:** Windows'un Ses karıştırıcısındaki "Sıfırla" düğmesiyle aynı.

## Kurulum

1. [Sürümler (Releases)](../../releases) sayfasından `MikrofonSecici.exe`'yi indir ve kalıcı bir klasöre koy.
2. Çift tıklayıp çalıştır. Simge saatin yanında çıkar; görünmüyorsa `^` okuna bak.
3. Windows açılışında kendiliğinden başlasın istiyorsan `baslangica-ekle.ps1`'i exe ile aynı klasöre koyup çalıştır:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\baslangica-ekle.ps1
   ```

   Kaldırmak için: Görev Yöneticisi → Başlangıç uygulamaları → MikrofonSecici → Devre dışı bırak.

## Performans

Çok hafif. 20 çekirdekli bir dizüstünde, bildirim alanında beklerken ölçüldü:

- **İşlemci:** makinenin %0,01'inin çok altında (140 saniyede yaklaşık 125 ms işlemci süresi).
- **Bellek:** yaklaşık 26 MB özel (çoğu .NET çalışma ortamı), zamanla artmaz.
- **Windows kaynakları (handle):** sabit (~318); ses ve süreç nesneleri iş biter bitmez bırakılır.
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
