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
        var mainWindow = new MainWindow(baslangicYolu);
        return app.Run(mainWindow);
    }
}
