using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop;

/// <summary>
/// MainWindow.xaml için etkileşim mantığı
/// </summary>
public partial class MainWindow : Window
{
    public RezervasyonSistemi Sistem { get; } = new();
    public string? AktifDosyaYolu { get; private set; }

    public MainWindow(string? baslangicYolu = null)
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            // 1. Parametre olarak dosya yolu verilmişse doğrudan yükle
            // if (!string.IsNullOrWhiteSpace(baslangicYolu) && File.Exists(baslangicYolu))
            // {
            //     BaslangicDosyasiYukle(Path.GetFullPath(baslangicYolu));
            //     return;
            // }

            // 2. Varsayılan Data/baslangic.json varsa otomatik olarak yükle
            // var varsayilanYol = Path.Combine(AppContext.BaseDirectory, "Data", "baslangic.json");
            // if (File.Exists(varsayilanYol))
            // {
            //     BaslangicDosyasiYukle(varsayilanYol);
            //     return;
            // }

            // var calismaDiziniVarsayilan = Path.Combine(Directory.GetCurrentDirectory(), "Data", "baslangic.json");
            // if (File.Exists(calismaDiziniVarsayilan))
            // {
            //     BaslangicDosyasiYukle(calismaDiziniVarsayilan);
            //     return;
            // }

            // Dosya bulunamadıysa kullanıcıyı karşılama ekranında bilgilendir
            MesajGoster("Lütfen bir başlangıç dosyası seçiniz.", BilgiTuru.Bilgi);
        };
    }

    /// <summary>
    /// Seçilen başlangıç dosyasını okur, doğrular ve sistem durumunu baştan kurar.
    /// </summary>
    public bool BaslangicDosyasiYukle(string dosyaYolu)
    {
        try
        {
            if (!File.Exists(dosyaYolu))
            {
                MesajGoster($"Seçilen dosya bulunamadı: {dosyaYolu}", BilgiTuru.Hata);
                return false;
            }

            var jsonMetin = File.ReadAllText(dosyaYolu);
            var veri = JsonSerializer.Deserialize<BaslangicVerisi>(jsonMetin);

            if (veri is null)
            {
                MesajGoster("Başlangıç dosyası boş veya beklenen formatta değil.", BilgiTuru.Hata);
                return false;
            }

            // Rezervasyon sistemine durumu yükle (Tüm durum sıfırlanır)
            Sistem.DurumuYukle(veri);
            AktifDosyaYolu = Path.GetFullPath(dosyaYolu);

            // Arayüz başlık ve özet rozetlerini güncelle
            TxtAktifDosyaAdi.Text = Path.GetFileName(AktifDosyaYolu);
            TxtAktifDosyaAdi.ToolTip = AktifDosyaYolu;
            PnlOzetRozetler.Visibility = Visibility.Visible;
            TxtOzetSaat.Text = veri.Saat.ToString("yyyy-MM-dd HH:mm");
            TxtOzetKaynakSayisi.Text = $"{veri.Kaynaklar.Count} Kaynak";
            TxtOzetKullaniciSayisi.Text = $"{veri.Kullanicilar.Count} Kullanıcı";

            TxtSimuleSaatAlt.Text = $"Simüle Saat: {veri.Saat:yyyy-MM-dd HH:mm}";
            TxtAltDurum.Text = $"{Path.GetFileName(AktifDosyaYolu)} başarıyla yüklendi ({DateTime.Now:HH:mm:ss})";

            // Detay kartını güncelle
            var kaynaklarListesi = veri.Kaynaklar.Count > 0
                ? string.Join(", ", veri.Kaynaklar.Select(k => $"{k.Ad} ({k.Tur})"))
                : "Kaynak tanımlanmamış";
            var kullanicilarListesi = veri.Kullanicilar.Count > 0
                ? string.Join(", ", veri.Kullanicilar.Select(k => $"{k.Ad} [{k.Rol}, {k.Bakiye} TL]"))
                : "Kullanıcı tanımlanmamış";

            TxtDetayliDosyaBilgisi.Text =
                $"• Dosya: {Path.GetFileName(AktifDosyaYolu)}\n" +
                $"• Simüle Başlangıç Saati: {veri.Saat:yyyy-MM-dd HH:mm}\n" +
                $"• Tanımlı Kaynaklar ({veri.Kaynaklar.Count}): {kaynaklarListesi}\n" +
                $"• Tanımlı Kullanıcılar ({veri.Kullanicilar.Count}): {kullanicilarListesi}\n" +
                $"• Kaynak Türleri ({veri.KaynakTurleri.Count}): {string.Join(", ", veri.KaynakTurleri.Keys)}\n" +
                $"• Rol Kuralları ({veri.Roller.Count}): {string.Join(", ", veri.Roller.Keys)}\n" +
                $"• Bakım Pencereleri: {veri.BakimPencereleri.Count} adet tanımlı";

            // Karşılama ekranını gizle, ana ekranı aç
            PnlKarsilama.Visibility = Visibility.Collapsed;
            PnlAnaCalismaAlani.Visibility = Visibility.Visible;

            MesajGoster($"Başlangıç dosyası başarıyla yüklendi: {Path.GetFileName(AktifDosyaYolu)} (Tüm durum sıfırlandı)", BilgiTuru.Basari);
            return true;
        }
        catch (JsonException ex)
        {
            MesajGoster($"JSON sözdizimi hatası: {ex.Message}", BilgiTuru.Hata);
            return false;
        }
        catch (IOException ex)
        {
            MesajGoster($"Dosya okuma hatası: {ex.Message}", BilgiTuru.Hata);
            return false;
        }
        catch (Exception ex)
        {
            MesajGoster($"Beklenmeyen hata: {ex.Message}", BilgiTuru.Hata);
            return false;
        }
    }

    private void BtnDosyaSec_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Title = "Başlangıç JSON Dosyası Seç",
            Filter = "JSON Dosyaları (*.json)|*.json|Tüm Dosyalar (*.*)|*.*"
        };

        if (!string.IsNullOrEmpty(AktifDosyaYolu) && File.Exists(AktifDosyaYolu))
        {
            openFileDialog.InitialDirectory = Path.GetDirectoryName(AktifDosyaYolu);
        }
        else
        {
            var dataKlasoru = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            if (Directory.Exists(dataKlasoru))
            {
                openFileDialog.InitialDirectory = dataKlasoru;
            }
        }

        if (openFileDialog.ShowDialog() == true)
        {
            BaslangicDosyasiYukle(openFileDialog.FileName);
        }
    }

    private void BtnYenidenYukle_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(AktifDosyaYolu))
        {
            MesajGoster("Önce bir başlangıç dosyası seçmelisiniz.", BilgiTuru.Uyari);
            return;
        }

        PnlAnaCalismaAlani.Visibility = Visibility.Collapsed;
        PnlKarsilama.Visibility = Visibility.Visible;


        // Rozetleri sıfırla
        PnlOzetRozetler.Visibility = Visibility.Collapsed;
        TxtOzetSaat.Text = "-";
        TxtOzetKaynakSayisi.Text = "0 Kaynak";
        TxtOzetKullaniciSayisi.Text = "0 Kullanıcı";
        TxtSimuleSaatAlt.Text = "Simüle Saat: -";
        TxtAltDurum.Text = "Hazır";
        TxtAktifDosyaAdi.Text = "Seçilmedi";
        TxtAktifDosyaAdi.ToolTip = null;
    }

    private void BtnKapatDurumMesaji_Click(object sender, RoutedEventArgs e)
    {
        BrdDurumMesaji.Visibility = Visibility.Collapsed;
    }

    private void MesajGoster(string mesaj, BilgiTuru tur)
    {
        TxtDurumMesaji.Text = mesaj;
        BrdDurumMesaji.Visibility = Visibility.Visible;

        switch (tur)
        {
            case BilgiTuru.Basari:
                BrdDurumMesaji.Background = new SolidColorBrush(Color.FromRgb(232, 245, 233)); // Açık yeşil
                TxtDurumMesaji.Foreground = new SolidColorBrush(Color.FromRgb(46, 125, 50));
                IcnDurum.Kind = PackIconKind.CheckCircleOutline;
                IcnDurum.Foreground = new SolidColorBrush(Color.FromRgb(46, 125, 50));
                break;

            case BilgiTuru.Hata:
                BrdDurumMesaji.Background = new SolidColorBrush(Color.FromRgb(255, 235, 238)); // Açık kırmızı
                TxtDurumMesaji.Foreground = new SolidColorBrush(Color.FromRgb(198, 40, 40));
                IcnDurum.Kind = PackIconKind.AlertCircleOutline;
                IcnDurum.Foreground = new SolidColorBrush(Color.FromRgb(198, 40, 40));
                break;

            case BilgiTuru.Uyari:
                BrdDurumMesaji.Background = new SolidColorBrush(Color.FromRgb(255, 248, 225)); // Açık sarı
                TxtDurumMesaji.Foreground = new SolidColorBrush(Color.FromRgb(245, 124, 0));
                IcnDurum.Kind = PackIconKind.AlertOutline;
                IcnDurum.Foreground = new SolidColorBrush(Color.FromRgb(245, 124, 0));
                break;

            case BilgiTuru.Bilgi:
            default:
                BrdDurumMesaji.Background = new SolidColorBrush(Color.FromRgb(227, 242, 253)); // Açık mavi
                TxtDurumMesaji.Foreground = new SolidColorBrush(Color.FromRgb(21, 101, 192));
                IcnDurum.Kind = PackIconKind.InformationOutline;
                IcnDurum.Foreground = new SolidColorBrush(Color.FromRgb(21, 101, 192));
                break;
        }
    }

    private enum BilgiTuru
    {
        Bilgi,
        Basari,
        Uyari,
        Hata
    }
}
