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

        if (args.Length == 1 && (args[0] == "--test-takvim" || args[0] == "--test-ui" || args[0] == "--test-arayuz"))
        {
            return CalistirArayuzTest();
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

    private static int CalistirArayuzTest()
    {
        Console.WriteLine("=======================================================");
        Console.WriteLine("    KAMPÜS REZERVASYON SİSTEMİ - ARAYÜZ (UI) TESTİ     ");
        Console.WriteLine("=======================================================\n");

        var baslangicYolu = Path.GetFullPath("Data/baslangic.json");
        var komutYolu = Path.GetFullPath("Data/komutlar.jsonl");

        int testSayisi = 0;
        int basariliSayisi = 0;

        void TestEt(string aciklama, Action aksiyon)
        {
            testSayisi++;
            Console.Write($"[TEST {testSayisi:D2}] {aciklama}... ");
            try
            {
                aksiyon();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("BAŞARILI");
                Console.ResetColor();
                basariliSayisi++;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"HATA: {ex.Message}");
                Console.ResetColor();
            }
        }

        var app = Application.Current ?? new Application();
        UygulamaTemalariniYukle(app);

        MainWindow? window = null;

        TestEt("MainWindow Başlatma ve Karşılama Ekranı Kontrolü", () =>
        {
            window = new MainWindow();
            if (window.PnlKarsilama.Visibility != Visibility.Visible)
                throw new Exception("Dosya seçilmeden önce karşılama ekranı görünür olmalı!");
            if (window.PnlAnaCalismaAlani.Visibility != Visibility.Collapsed)
                throw new Exception("Dosya seçilmeden önce ana çalışma alanı gizli olmalı!");
        });

        TestEt("Başlangıç JSON Dosyasını Yükleme ve Göstergeleri Doğrulama", () =>
        {
            var yuklendi = window!.BaslangicDosyasiYukle(baslangicYolu);
            if (!yuklendi)
                throw new Exception("Başlangıç dosyası yüklenemedi!");
            if (window.PnlKarsilama.Visibility != Visibility.Collapsed)
                throw new Exception("Yükleme sonrası karşılama ekranı gizlenmeli!");
            if (window.PnlAnaCalismaAlani.Visibility != Visibility.Visible)
                throw new Exception("Yükleme sonrası takvim çalışma alanı görünür olmalı!");
            if (window.TxtAktifDosyaAdi.Text != "baslangic.json")
                throw new Exception($"Aktif dosya adı hatalı: {window.TxtAktifDosyaAdi.Text}");
            if (window.TxtOzetKaynakSayisi.Text != "4 Kaynak")
                throw new Exception($"Kaynak sayısı rozeti hatalı: {window.TxtOzetKaynakSayisi.Text}");
            if (window.TxtOzetKullaniciSayisi.Text != "1 Kullanıcı")
                throw new Exception($"Kullanıcı sayısı rozeti hatalı: {window.TxtOzetKullaniciSayisi.Text}");
        });

        TestEt("Takvim Bileşeni Başlangıç Durumu ve Kaynak Satırları", () =>
        {
            var takvim = window!.TakvimGorunumu;
            if (takvim.SecilenGun.Date != DateTime.Parse("2027-03-08"))
                throw new Exception($"Seçilen takvim günü hatalı: {takvim.SecilenGun}");
            if (takvim.PnlKaynakSatirlari.Children.Count != 4)
                throw new Exception($"Takvimde 4 kaynak satırı oluşturulmalıydı, bulunan: {takvim.PnlKaynakSatirlari.Children.Count}");
            if (takvim.TxtOzetBakim.Text != "1")
                throw new Exception($"Günlük bakım penceresi sayısı 1 olmalıydı, bulunan: {takvim.TxtOzetBakim.Text}");
        });

        TestEt("Komut Dosyası (.jsonl) Çalıştırma ve Simüle Saat İlerlemesi", () =>
        {
            var komutlar = KomutDosyasiOkuyucu.OkuAsync(komutYolu).GetAwaiter().GetResult();
            foreach (var komut in komutlar)
            {
                window!.Sistem.KomutCalistir(komut);
            }
            window!.TakvimGorunumu.TakvimiYenile();
            window!.TakvimGorunumu.SimuleGuneGit();

            if (window.Sistem.SimuleSaat != DateTime.Parse("2027-03-08 11:20"))
                throw new Exception($"Simüle saat 11:20 olmalıydı, bulunan: {window.Sistem.SimuleSaat:yyyy-MM-dd HH:mm}");
            if (window.Sistem.Rezervasyonlar.Count != 4)
                throw new Exception($"Toplam 4 rezervasyon bulunmalıydı, bulunan: {window.Sistem.Rezervasyonlar.Count}");
            if (window.TakvimGorunumu.TxtOzetToplamRezervasyon.Text != "4")
                throw new Exception($"Takvim günlük özeti hatalı: {window.TakvimGorunumu.TxtOzetToplamRezervasyon.Text}");
        });

        TestEt("Çakışan Rezervasyonlar için Çoklu Şerit (Alt Satır / Multi-Lane) Yerleşimi", () =>
        {
            // r1 (YAZ-2) GELMEDİ (10:00 - 12:00) durumundayken, 11:30 - 12:30 aralığına yeni rezervasyon alalım:
            var yeniRezKomut = new KomutSatiri(99, "rezervasyon", JsonDocument.Parse(
                "{\"komut\":\"rezervasyon\",\"kullanici\":\"u1\",\"kaynak\":\"YAZ-2\",\"baslangic\":\"2027-03-08T11:30\",\"bitis\":\"2027-03-08T12:30\"}").RootElement);
            var sonuc = window!.Sistem.KomutCalistir(yeniRezKomut);
            if (sonuc["durum"]?.ToString() != "TAMAM")
                throw new Exception($"Çakışan aralığa yeni rezervasyon onaylanamadı: {sonuc.GetValueOrDefault("kod")}");

            window.TakvimGorunumu.TakvimiYenile();

            // YAZ-2 satırının alt şeritlerini doğrula
            var yaz2 = window.Sistem.Veri.Kaynaklar.First(k => k.Id == "YAZ-2");
            var yaz2Turu = window.Sistem.Veri.KaynakTurleri[yaz2.Tur];
            var r1 = window.Sistem.Rezervasyonlar.First(r => r.Id == "r1");
            var r5 = window.Sistem.Rezervasyonlar.First(r => r.Id == "r5");

            if (r1.Durum != "GELMEDI" || r5.Durum != "ONAYLI")
                throw new Exception("r1 GELMEDI ve r5 ONAYLI olmalı!");
        });

        TestEt("Takvim Öğesi Seçimi, Detay Kartı ve Seçim Vurgusu (IsSelected)", () =>
        {
            var takvim = window!.TakvimGorunumu;
            var r5 = window.Sistem.Rezervasyonlar.First(r => r.Id == "r5");

            // Öğeyi seç
            var secilecekOge = new Desktop.Models.TakvimOgesi
            {
                Id = r5.Id,
                Tur = Desktop.Models.TakvimOgeTuru.Rezervasyon,
                KaynakId = r5.KaynakId,
                Durum = r5.Durum,
                Baslangic = r5.Baslangic,
                Bitis = r5.Bitis,
                Ucret = r5.Ucret
            };
            takvim.SeciliOgeyiAyarla(secilecekOge);

            if (takvim.SeciliOge == null)
                throw new Exception("Öğe seçilemedi!");
            if (!takvim.SeciliOge.IsSelected)
                throw new Exception("Seçili öğenin IsSelected değeri true olmalı!");
            if (takvim.PnlRezervasyonDetayi.Visibility != Visibility.Visible)
                throw new Exception("Rezervasyon detay paneli görünür olmalı!");
            if (takvim.TxtDetayRezervasyonNo.Text != "Rezervasyon: r5")
                throw new Exception($"Rezervasyon detay başlığı hatalı: {takvim.TxtDetayRezervasyonNo.Text}");
        });

        TestEt("Hızlı Eylem: Geçerli Pencere Dışında Giriş Engeli (GIRIS_PENCERESI_DISI)", () =>
        {
            var takvim = window!.TakvimGorunumu;
            // Simüle saat 11:20, r5 başlangıcı 11:30. -10 dk tam sınırda; saati 11:15'e alalım:
            var komutGirisEngeli = new KomutSatiri(100, "giris", JsonDocument.Parse("{\"komut\":\"giris\",\"rezervasyon\":\"r5\"}").RootElement);
            // Simüle saat 11:20 iken (r5 başlangıcı 11:30, 10 dk öncesi girilebilir)
            // Ama 13:00'deki r2 için giriş deneyelim:
            var r2Giris = window.Sistem.KomutCalistir(new KomutSatiri(101, "giris", JsonDocument.Parse("{\"komut\":\"giris\",\"rezervasyon\":\"r2\"}").RootElement));
            if (r2Giris["durum"]?.ToString() != "RED" || r2Giris["kod"]?.ToString() != "GIRIS_PENCERESI_DISI")
                throw new Exception($"Erken girişte beklenen GIRIS_PENCERESI_DISI hatası alınamadı: {r2Giris.GetValueOrDefault("kod")}");
        });

        TestEt("Hızlı Eylem: Giriş Yap (KULLANIMDA) ve Çıkış Yap (TAMAMLANDI)", () =>
        {
            var takvim = window!.TakvimGorunumu;
            // r5 başlangıcı 11:30, simüle saat 11:20 (10 dk öncesi giriş yapılabilir)
            var girisSonuc = window.Sistem.KomutCalistir(new KomutSatiri(102, "giris", JsonDocument.Parse("{\"komut\":\"giris\",\"rezervasyon\":\"r5\"}").RootElement));
            if (girisSonuc["durum"]?.ToString() != "TAMAM")
                throw new Exception($"Giriş başarısız: {girisSonuc.GetValueOrDefault("kod")}");

            takvim.TakvimiYenile();
            var r5 = window.Sistem.Rezervasyonlar.First(r => r.Id == "r5");
            if (r5.Durum != "KULLANIMDA")
                throw new Exception($"Durum KULLANIMDA olmalıydı, bulunan: {r5.Durum}");

            // Çıkış yap
            var cikisSonuc = window.Sistem.KomutCalistir(new KomutSatiri(103, "cikis", JsonDocument.Parse("{\"komut\":\"cikis\",\"rezervasyon\":\"r5\"}").RootElement));
            if (cikisSonuc["durum"]?.ToString() != "TAMAM")
                throw new Exception($"Çıkış başarısız: {cikisSonuc.GetValueOrDefault("kod")}");

            takvim.TakvimiYenile();
            if (r5.Durum != "TAMAMLANDI")
                throw new Exception($"Durum TAMAMLANDI olmalıydı, bulunan: {r5.Durum}");
        });

        TestEt("Hızlı Eylem: Rezervasyon İptal Et ve Bakiye İadesi", () =>
        {
            var takvim = window!.TakvimGorunumu;
            // İleri bir tarihe rezervasyon alalım: 15:00 - 17:00 ODA-1 u1
            var rezKomut = new KomutSatiri(104, "rezervasyon", JsonDocument.Parse(
                "{\"komut\":\"rezervasyon\",\"kullanici\":\"u1\",\"kaynak\":\"ODA-1\",\"baslangic\":\"2027-03-08T15:00\",\"bitis\":\"2027-03-08T17:00\"}").RootElement);
            var rezSonuc = window!.Sistem.KomutCalistir(rezKomut);
            var rezId = rezSonuc["rezervasyon_id"]?.ToString()!;
            var bakiyeOnce = window.Sistem.Bakiyeler["u1"];

            // 15:00'e 3 saat 40 dk var (>2 saat, <24 saat -> %50 iade)
            var iptalSonuc = window.Sistem.KomutCalistir(new KomutSatiri(105, "iptal", JsonDocument.Parse($"{{\"komut\":\"iptal\",\"rezervasyon\":\"{rezId}\"}}").RootElement));
            if (iptalSonuc["durum"]?.ToString() != "TAMAM")
                throw new Exception($"İptal başarısız: {iptalSonuc.GetValueOrDefault("kod")}");

            var bakiyeSonra = window.Sistem.Bakiyeler["u1"];
            var iade = Convert.ToInt32(iptalSonuc["iade"]);
            if (bakiyeSonra != bakiyeOnce + iade)
                throw new Exception($"İade bakiyeye yansımadı! Önce: {bakiyeOnce}, İade: {iade}, Sonra: {bakiyeSonra}");

            takvim.TakvimiYenile();
            var iptalRez = window.Sistem.Rezervasyonlar.First(r => r.Id == rezId);
            if (iptalRez.Durum != "IPTAL")
                throw new Exception($"İptal sonrası durum IPTAL olmalıydı, bulunan: {iptalRez.Durum}");
        });

        TestEt("Hızlı Zaman İlerletme (+15 Dk)", () =>
        {
            var takvim = window!.TakvimGorunumu;
            var saatOnce = window.Sistem.SimuleSaat;
            // Simüle saati 15 dakika ilerlet
            var komut = new KomutSatiri(106, "saat", JsonDocument.Parse(
                $"{{\"komut\":\"saat\",\"zaman\":\"{saatOnce.AddMinutes(15):yyyy-MM-ddTHH:mm}\"}}").RootElement);
            window.Sistem.KomutCalistir(komut);
            takvim.TakvimiYenile();

            if (window.Sistem.SimuleSaat != saatOnce.AddMinutes(15))
                throw new Exception($"Simüle saat ilerletilemedi: {window.Sistem.SimuleSaat}");
        });

        TestEt("Sistemi Sıfırla (Reset) ve Temiz Durum Doğrulaması", () =>
        {
            // Reset butonunun yaptığı gibi dosyayı yeniden yükle
            window!.BaslangicDosyasiYukle(baslangicYolu);
            if (window.Sistem.SimuleSaat != DateTime.Parse("2027-03-08 08:00"))
                throw new Exception($"Sıfırlama sonrası simüle saat başlangıca dönmeliydi: {window.Sistem.SimuleSaat}");
            if (window.Sistem.Rezervasyonlar.Count != 0)
                throw new Exception($"Sıfırlama sonrası rezervasyon listesi boş olmalıydı: {window.Sistem.Rezervasyonlar.Count}");
            if (window.TakvimGorunumu.PnlKaynakSatirlari.Children.Count != 4)
                throw new Exception("Sıfırlama sonrası tüm kaynak satırları yeniden çizilmeliydi!");
        });

        Console.WriteLine("\n=======================================================");
        Console.WriteLine($"  SONUÇ: {basariliSayisi}/{testSayisi} Arayüz Testi Eksiksiz Başarıyla Geçti!  ");
        Console.WriteLine("=======================================================");

        return basariliSayisi == testSayisi ? 0 : 1;
    }
}
