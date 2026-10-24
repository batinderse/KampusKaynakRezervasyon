using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public partial class YeniKayitlarControl : UserControl
{
    private RezervasyonSistemi? _sistem;
    private bool _listelerYukleniyor;
    public YeniKayitlarControl() => InitializeComponent();
    public event Action? SistemGuncellendi;

    public void Bagla(RezervasyonSistemi sistem, bool yeniBaslangic = false)
    {
        _sistem = sistem;
        _listelerYukleniyor = true;
        if (yeniBaslangic)
        {
            AlanlariSifirla();
        }
        CmbRol.ItemsSource = sistem.Veri.Roller.Keys.ToList();
        CmbRol.SelectedIndex = CmbRol.Items.Count > 0 ? 0 : -1;
        CmbKaynakTuru.ItemsSource = sistem.Veri.KaynakTurleri.Keys.ToList();
        CmbKaynakTuru.SelectedIndex = CmbKaynakTuru.Items.Count > 0 ? 0 : -1;
        LstIzinliRoller.ItemsSource = sistem.Veri.Roller.Keys.ToList();
        LstSertifikalar.ItemsSource = sistem.Veri.KaynakTurleri.Values
            .Where(t => !string.IsNullOrWhiteSpace(t.Sertifika))
            .Select(t => t.Sertifika!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (var rol in LstIzinliRoller.Items) LstIzinliRoller.SelectedItems.Add(rol);
        if (CmbRol.SelectedItem is string rolAdi && sistem.Veri.Roller.TryGetValue(rolAdi, out var kural))
            TxtBakiye.Text = kural.HaftalikKota.ToString(CultureInfo.InvariantCulture);
        _listelerYukleniyor = false;
    }

    // Yeni başlangıç dosyasında önceki oturumun girdileri ve sonuç mesajları kalmaz.
    private void AlanlariSifirla()
    {
        TxtKullaniciId.Text = "";
        TxtKullaniciAd.Text = "";
        TxtBakiye.Text = "0";
        TxtGuvenilirlik.Text = "80";
        TxtKullaniciSonuc.Text = "";
        TxtKaynakId.Text = "";
        TxtKaynakAd.Text = "";
        TxtKaynakSonuc.Text = "";
    }

    private void KullaniciEkle_Click(object sender, RoutedEventArgs e)
    {
        if (_sistem is null) return;
        if (!int.TryParse(TxtBakiye.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bakiye) ||
            !int.TryParse(TxtGuvenilirlik.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var guvenilirlik))
        {
            SonucYaz(TxtKullaniciSonuc, "Bakiye ve güvenilirlik tam sayı olmalıdır.", false);
            return;
        }

        var sonuc = Komut("kullanici_ekle", new
        {
            id = TxtKullaniciId.Text.Trim(),
            ad = TxtKullaniciAd.Text.Trim(),
            rol = CmbRol.SelectedItem?.ToString(),
            sertifikalar = LstSertifikalar.SelectedItems.Cast<string>().ToArray(),
            bakiye,
            guvenilirlik
        });
        if (Basarili(sonuc))
        {
            var mesaj = $"Kullanıcı {TxtKullaniciId.Text.Trim()} eklendi.";
            KullaniciAlanlariniTemizle();
            SonucYaz(TxtKullaniciSonuc, mesaj, true);
            SistemGuncellendi?.Invoke();
        }
        else
        {
            SonucYaz(TxtKullaniciSonuc, HataMetni(sonuc), false);
        }
    }

    private void KaynakEkle_Click(object sender, RoutedEventArgs e)
    {
        if (_sistem is null) return;
        var sonuc = Komut("kaynak_ekle", new
        {
            id = TxtKaynakId.Text.Trim(),
            ad = TxtKaynakAd.Text.Trim(),
            tur = CmbKaynakTuru.SelectedItem?.ToString(),
            izinli_roller = LstIzinliRoller.SelectedItems.Cast<string>().ToArray()
        });
        if (Basarili(sonuc))
        {
            var mesaj = $"Kaynak {TxtKaynakId.Text.Trim()} eklendi.";
            KaynakAlanlariniTemizle();
            SonucYaz(TxtKaynakSonuc, mesaj, true);
            SistemGuncellendi?.Invoke();
        }
        else
        {
            SonucYaz(TxtKaynakSonuc, HataMetni(sonuc), false);
        }
    }

    private void CmbRol_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_listelerYukleniyor || _sistem is null || CmbRol.SelectedItem is not string rolAdi) return;
        if (_sistem.Veri.Roller.TryGetValue(rolAdi, out var rol))
            TxtBakiye.Text = rol.HaftalikKota.ToString(CultureInfo.InvariantCulture);
    }

    private void KullaniciAlanlariniTemizle()
    {
        TxtKullaniciId.Clear();
        TxtKullaniciAd.Clear();
        LstSertifikalar.UnselectAll();
        if (_sistem is not null && CmbRol.SelectedItem is string rolAdi && _sistem.Veri.Roller.TryGetValue(rolAdi, out var rol))
            TxtBakiye.Text = rol.HaftalikKota.ToString(CultureInfo.InvariantCulture);
        TxtGuvenilirlik.Text = "80";
    }

    private void KaynakAlanlariniTemizle()
    {
        TxtKaynakId.Clear();
        TxtKaynakAd.Clear();
        LstIzinliRoller.UnselectAll();
        foreach (var rol in LstIzinliRoller.Items) LstIzinliRoller.SelectedItems.Add(rol);
    }

    private Dictionary<string, object?> Komut(string tur, object veri)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(veri));
        return _sistem!.KomutCalistir(new KomutSatiri(0, tur, doc.RootElement.Clone()));
    }

    private static bool Basarili(Dictionary<string, object?> sonuc) => sonuc.GetValueOrDefault("durum")?.ToString() == "TAMAM";
    private static string HataMetni(Dictionary<string, object?> sonuc)
    {
        var kod = sonuc.GetValueOrDefault("kod")?.ToString() ?? "BILINMEYEN_HATA";
        return $"{kod}: {HataSozlugu.Aciklama(kod, "Kayıt eklenemedi.")}";
    }

    private static void SonucYaz(TextBlock alan, string mesaj, bool basarili)
    {
        alan.Text = mesaj;
        alan.Foreground = new System.Windows.Media.SolidColorBrush(basarili
            ? System.Windows.Media.Color.FromRgb(46, 125, 50)
            : System.Windows.Media.Color.FromRgb(183, 28, 28));
    }
}
