# Kampüs Kaynak Rezervasyon Sistemi

Gereksinim: .NET 8 SDK.

## Windows

Proje klasöründe PowerShell açıp örnek senaryoyu çalıştırın:

```powershell
.\calistir.bat .\Data\baslangic.json .\Data\komutlar.jsonl > .\sonuclar_uretilen.jsonl
```

Uygulama her komut için bir JSON satırı üretir. Beklenen örnek sonuçlar `Data/sonuclar.jsonl` içindedir; üretilen sonucu ayrı dosyaya yazın.

Varsayılan örneği doğrudan çalıştırmak için:

```powershell
.\calistir.bat
```

Varsayılan olarak `Data` klasöründeki başlangıç ve komut dosyaları kullanılır. Betik, .NET'in NuGet ayarlarını proje içindeki yerel bir profile yönlendirir; bu proje harici NuGet paketi gerektirmez.

## Linux / macOS

```sh
./calistir.sh Data/baslangic.json Data/komutlar.jsonl > sonuclar_uretilen.jsonl
```
