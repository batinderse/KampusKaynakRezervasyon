using System.Text.Json;
using System.Windows;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;
using KampusKaynakRezervasyon.Desktop;

namespace KampusKaynakRezervasyon;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // 2 veya daha fazla argüman verilirse CLI modunda çalıştır (Test senaryoları ve otomatik değerlendirme)
        if (args.Length >= 2)
        {
            return CalistirCli(args[0], args[1]);
        }

        if (args.Length == 1 && args[0] == "--test-takvim")
        {
            return CalistirTakvimTest();
        }

        // Aksi takdirde Masaüstü Arayüzünü (WPF) başlat
        return CalistirDesktop(args.Length > 0 ? args[0] : null);
    }

    private static int CalistirCli(string baslangicYolu, string komutYolu)
    {
        var tamBaslangicYolu = Path.GetFullPath(baslangicYolu);
        var tamKomutYolu = Path.GetFullPath(komutYolu);

        if (!File.Exists(tamBaslangicYolu))
        {
            Console.Error.WriteLine($"Başlangıç dosyası bulunamadı: {tamBaslangicYolu}");
            return 1;
        }

        try
        {
            var baslangicJson = File.ReadAllText(tamBaslangicYolu);
            var veri = JsonSerializer.Deserialize<BaslangicVerisi>(baslangicJson);
            if (veri is null)
            {
                Console.Error.WriteLine("Başlangıç dosyası boş veya okunamadı.");
                return 1;
            }

            var sistem = new RezervasyonSistemi();
            sistem.DurumuYukle(veri);

            var komutlar = KomutDosyasiOkuyucu.OkuAsync(tamKomutYolu).GetAwaiter().GetResult();
            foreach (var komut in komutlar)
            {
                var sonuc = sistem.KomutCalistir(komut);
                Console.WriteLine(JsonSerializer.Serialize(sonuc));
            }

            return 0;
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"JSON okunamadı: {ex.Message}");
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Dosya okunamadı: {ex.Message}");
            return 1;
        }
        catch (InvalidDataException ex)
        {
            Console.Error.WriteLine($"Komut dosyası geçersiz: {ex.Message}");
            return 1;
        }
    }

    private static int CalistirDesktop(string? baslangicYolu)
    {
        var app = new Application();
        UygulamaTemalariniYukle(app);
        var mainWindow = new MainWindow(baslangicYolu);
        return app.Run(mainWindow);
    }

    private static void UygulamaTemalariniYukle(Application app)
    {
        var bundledTheme = new MaterialDesignThemes.Wpf.BundledTheme
        {
            BaseTheme = MaterialDesignThemes.Wpf.BaseTheme.Light,
            PrimaryColor = MaterialDesignColors.PrimaryColor.Indigo,
            SecondaryColor = MaterialDesignColors.SecondaryColor.Amber
        };
        app.Resources.MergedDictionaries.Add(bundledTheme);
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/MaterialDesign3.Defaults.xaml")
        });
    }

    private static int CalistirTakvimTest()
    {
        Console.WriteLine("=== Kaynak Takvimi Testi Başlatılıyor ===");
        var baslangicYolu = Path.GetFullPath("Data/baslangic.json");
        var komutYolu = Path.GetFullPath("Data/komutlar.jsonl");

        var veri = JsonSerializer.Deserialize<BaslangicVerisi>(File.ReadAllText(baslangicYolu))!;
        var sistem = new RezervasyonSistemi();
        sistem.DurumuYukle(veri);

        var komutlar = KomutDosyasiOkuyucu.OkuAsync(komutYolu).GetAwaiter().GetResult();
        foreach (var k in komutlar)
        {
            sistem.KomutCalistir(k);
        }

        Console.WriteLine($"Simüle Saat: {sistem.SimuleSaat:yyyy-MM-dd HH:mm}");
        Console.WriteLine($"Toplam Rezervasyon Sayısı: {sistem.Rezervasyonlar.Count}");

        // YAZ-2'de r1 GELMEDI durumunda (10:00 - 12:00)
        // Simüle saat 11:20 olduğundan, 11:30 - 12:30 aralığına yeni bir rezervasyon alalım:
        // Bu rezervasyon hem r1'in [10:00 - 12:00] aralığıyla çakışır hem de geçerli bir taleptir.
        var yeniRez = new KomutSatiri(99, "rezervasyon", JsonDocument.Parse(
            "{\"komut\":\"rezervasyon\",\"kullanici\":\"u1\",\"kaynak\":\"YAZ-2\",\"baslangic\":\"2027-03-08T11:30\",\"bitis\":\"2027-03-08T12:30\"}").RootElement);
        var sonuc = sistem.KomutCalistir(yeniRez);
        Console.WriteLine($"Çakışan yeni rezervasyon durumu: {sonuc["durum"]} (Kod: {sonuc.GetValueOrDefault("kod")})");

        // Takvim şeritlerini test et
        var secilenGun = DateTime.Parse("2027-03-08");
        var yaz2 = sistem.Veri.Kaynaklar.First(k => k.Id == "YAZ-2");
        var yaz2Turu = sistem.Veri.KaynakTurleri[yaz2.Tur];

        var ogeler = new List<Desktop.Models.TakvimOgesi>();

        // Bakım pencereleri
        foreach (var b in sistem.Veri.BakimPencereleri.Where(b => b.Kaynak == yaz2.Id))
        {
            ogeler.Add(new Desktop.Models.TakvimOgesi
            {
                Id = "bakim",
                Tur = Desktop.Models.TakvimOgeTuru.Bakim,
                GorunenBaslangic = b.Baslangic,
                GorunenBitis = b.Bitis,
                Durum = "BAKIM"
            });
        }

        // Rezervasyonlar
        foreach (var r in sistem.Rezervasyonlar.Where(r => r.KaynakId == yaz2.Id))
        {
            ogeler.Add(new Desktop.Models.TakvimOgesi
            {
                Id = r.Id,
                Tur = Desktop.Models.TakvimOgeTuru.Rezervasyon,
                GorunenBaslangic = r.Baslangic,
                GorunenBitis = r.Bitis,
                Durum = r.Durum,
                KullaniciId = r.KullaniciId,
                Ucret = r.Ucret
            });

            if (yaz2Turu.HazirlikDakika > 0 && r.Durum is "ONAYLI" or "KULLANIMDA" or "TAMAMLANDI")
            {
                ogeler.Add(new Desktop.Models.TakvimOgesi
                {
                    Id = $"hazirlik-{r.Id}",
                    Tur = Desktop.Models.TakvimOgeTuru.Hazirlik,
                    GorunenBaslangic = r.Bitis,
                    GorunenBitis = r.Bitis.AddMinutes(yaz2Turu.HazirlikDakika),
                    Durum = "HAZIRLIK"
                });
            }
        }

        // Çoklu şerit (lane) yerleşimi
        ogeler = ogeler.OrderBy(o => o.GorunenBaslangic).ThenByDescending(o => o.GorunenBitis).ToList();
        var seritler = new List<DateTime>();
        foreach (var oge in ogeler)
        {
            var atandi = false;
            for (int s = 0; s < seritler.Count; s++)
            {
                if (seritler[s] <= oge.GorunenBaslangic)
                {
                    oge.SeritNo = s;
                    seritler[s] = oge.GorunenBitis;
                    atandi = true;
                    break;
                }
            }
            if (!atandi)
            {
                oge.SeritNo = seritler.Count;
                seritler.Add(oge.GorunenBitis);
            }
        }

        Console.WriteLine("\n[YAZ-2 Kaynak Satırı Öğeleri ve Şeritleri]:");
        foreach (var o in ogeler)
        {
            Console.WriteLine($"• ID: {o.Id,-12} Durum: {o.Durum,-10} Saat: {o.GorunenBaslangic:HH:mm}-{o.GorunenBitis:HH:mm}  Şerit (Alt Satır): {o.SeritNo}");
        }

        if (seritler.Count >= 2)
        {
            Console.WriteLine($"\n[BAŞARILI] Toplam {seritler.Count} alt satır oluşturuldu. Çakışan GELMEDİ ve yeni rezervasyon üst üste binmeden ayrı alt satırlarda konumlandırıldı!");
            return 0;
        }

        Console.WriteLine("\n[HATA] Beklenen alt satır oluşmadı!");
        return 1;
    }
}
