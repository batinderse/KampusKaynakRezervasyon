# Kampüs Kaynak Rezervasyon Sistemi

Kampüs kaynakları için rezervasyon, paket talebi, bekleme kaydı ve simülasyon işlemlerini sağlayan Windows masaüstü uygulaması.

## Gereksinimler

- Windows 10 veya üzeri
- .NET 8 SDK
- NuGet paketlerini geri yüklemek için internet erişimi (veya paketin önceden önbelleğe alınmış olması)

Arayüz WPF kullanır ve `MaterialDesignThemes` NuGet paketine bağlıdır. İlk derlemede `dotnet restore` bu bağımlılığı NuGet üzerinden indirir. Dolayısıyla proje harici NuGet paketi olmadan derlenmez.

## Masaüstü arayüzünü çalıştırma

Proje klasöründe PowerShell açın:

```powershell
dotnet restore .\KampusKaynakRezervasyon.csproj
dotnet run --project .\KampusKaynakRezervasyon.csproj
```

Uygulama açılınca **Başlangıç Dosyası...** düğmesiyle bir JSON dosyası seçin. Örnek dosya `Data/baslangic.json` konumundadır. Bir dosyayı başlangıçta otomatik yüklemek için:

```powershell
dotnet run --project .\KampusKaynakRezervasyon.csproj -- .\Data\baslangic.json
```

Arayüzde kaynak takviminden günü ve kaynakları inceleyebilir, rezervasyon talep edebilir, kullanıcı panelinden bakiyeyi ve kayıtları görebilir, simüle saati ilerletebilir ve olay günlüğünü inceleyebilirsiniz. **Yeni Kayıtlar** sekmesi kullanıcı veya kaynak ekler. Durum uygulama belleğinde tutulur; başlangıç dosyasını yeniden yüklemek oturumu sıfırlar.

## Komut satırı senaryosu

Uygulamayı başlangıç JSON’u ve JSONL komut dosyasıyla başlatmak, her komutun JSON sonucunu standart çıktıya yazdırır:

```powershell
.\calistir.bat .\Data\baslangic.json .\Data\komutlar.jsonl > .\sonuclar_uretilen.jsonl
```

Beklenen örnek sonuçlar `Data/sonuclar.jsonl` dosyasındadır. Komut satırı modu WPF penceresi açmaz.

## Platform

Proje `net8.0-windows` ve WPF hedeflediği için masaüstü uygulaması Windows'ta çalışır. `calistir.sh` Unix benzeri sistemlerde destek varmış izlenimi vermemesi için yalnızca uyumsuzluğu bildirir. Linux/macOS için taşınabilir bir WPF arayüzü sağlanmamaktadır.

## Tasarım kararları

Arayüz tercihlerinin gerekçeleri için [Tasarım Kararları Raporu](TASARIM_KARARLARI.md) dosyasına bakın.
