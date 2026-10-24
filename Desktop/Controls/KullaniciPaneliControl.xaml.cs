using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public partial class KullaniciPaneliControl : UserControl
{
    private RezervasyonSistemi? _sistem;
    private bool _yukleniyor;
    private bool _secimDisaridan;

    public KullaniciPaneliControl() => InitializeComponent();

    /// <summary>Giriş/çıkış/iptal sonrası takvim ve göstergelerin yenilenmesi için.</summary>
    public event Action? SistemGuncellendi;
    public event Action<string?>? KullaniciSecimiDegisti;
    public string? SeciliKullaniciId => CmbKullanici.SelectedValue?.ToString();

    public void KullaniciSec(string? id)
    {
        if (id is null || !(_sistem?.Veri.Kullanicilar.Any(k => k.Id == id) ?? false)) return;
        _secimDisaridan = true;
        CmbKullanici.SelectedValue = id;
        _secimDisaridan = false;
        Yenile();
    }

    public void Bagla(RezervasyonSistemi sistem, bool yeniBaslangic = false)
    {
        _sistem = sistem;
        if (yeniBaslangic)
        {
            BrdEylemSonuc.Visibility = Visibility.Collapsed;
        }

        var seciliId = CmbKullanici.SelectedValue?.ToString();
        _yukleniyor = true;
        CmbKullanici.ItemsSource = sistem.Veri.Kullanicilar
            .Select(k => new KullaniciSecenegi(k.Id, $"{k.Ad} ({k.Id} • {k.Rol})")).ToList();
        CmbKullanici.SelectedValue = seciliId is not null && sistem.Veri.Kullanicilar.Any(k => k.Id == seciliId)
            ? seciliId
            : sistem.Veri.Kullanicilar.FirstOrDefault()?.Id;
        _yukleniyor = false;
        Yenile();
    }

    public void Yenile()
    {
        if (_sistem is null || CmbKullanici.SelectedValue is not string kullaniciId)
        {
            TxtBakiye.Text = "—";
            TxtGuvenilirlik.Text = "—";
            GridRezervasyonlar.ItemsSource = null;
            GridBeklemeler.ItemsSource = null;
            return;
        }

        var kullanici = _sistem.Veri.Kullanicilar.FirstOrDefault(k => k.Id == kullaniciId);
        TxtBakiye.Text = $"{_sistem.Bakiyeler.GetValueOrDefault(kullaniciId, kullanici?.Bakiye ?? 0)} KP";
        TxtGuvenilirlik.Text = $"{_sistem.Guvenilirlikler.GetValueOrDefault(kullaniciId, kullanici?.Guvenilirlik ?? 0)} / 100";
        GridRezervasyonlar.ItemsSource = _sistem.Rezervasyonlar
            .Where(r => r.KullaniciId == kullaniciId)
            .OrderBy(r => r.Baslangic)
            .Select(r => new RezervasyonSatiri(r.Id, r.KaynakId,
                r.Baslangic.ToString("yyyy-MM-dd HH:mm"), r.Bitis.ToString("yyyy-MM-dd HH:mm"), r.Durum, r.Ucret))
            .ToList();
        GridBeklemeler.ItemsSource = _sistem.Beklemeler
            .Where(b => b.KullaniciId == kullaniciId)
            .OrderBy(b => b.KayitSaati)
            .Select(b => new BeklemeSatiri(b.Id, b.KaynakId,
                b.Baslangic.ToString("yyyy-MM-dd HH:mm"), b.Bitis.ToString("yyyy-MM-dd HH:mm"),
                b.KayitSaati.ToString("yyyy-MM-dd HH:mm")))
            .ToList();
    }

    private void CmbKullanici_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_yukleniyor) return;
        if (!_secimDisaridan) KullaniciSecimiDegisti?.Invoke(SeciliKullaniciId);
        BrdEylemSonuc.Visibility = Visibility.Collapsed;
        Yenile();
    }

    private void Giris_Click(object sender, RoutedEventArgs e) => EylemCalistir(sender, RezervasyonEylemi.Giris);
    private void Cikis_Click(object sender, RoutedEventArgs e) => EylemCalistir(sender, RezervasyonEylemi.Cikis);
    private void Iptal_Click(object sender, RoutedEventArgs e) => EylemCalistir(sender, RezervasyonEylemi.Iptal);

    private void EylemCalistir(object sender, RezervasyonEylemi eylem)
    {
        if (_sistem is null || (sender as FrameworkElement)?.Tag is not string rezervasyonId) return;

        var sonuc = RezervasyonEylemleri.Calistir(_sistem, eylem, rezervasyonId);
        EylemSonucuGoster(sonuc);
        if (!sonuc.Basarili) return;

        Yenile();
        SistemGuncellendi?.Invoke();
    }

    private void EylemSonucuGoster(EylemBildirimi sonuc)
    {
        TxtEylemSonuc.Text = sonuc.Mesaj;
        TxtEylemSonuc.Foreground = new SolidColorBrush(sonuc.Basarili ? Color.FromRgb(27, 94, 32) : Color.FromRgb(183, 28, 28));
        BrdEylemSonuc.Background = new SolidColorBrush(sonuc.Basarili ? Color.FromRgb(232, 245, 233) : Color.FromRgb(255, 235, 238));
        BrdEylemSonuc.Visibility = Visibility.Visible;
    }

    private sealed record KullaniciSecenegi(string Id, string GorunenAd);

    private sealed record RezervasyonSatiri(string Id, string Kaynak, string Baslangic, string Bitis, string Durum, int Ucret)
    {
        // Hangi düğmenin gösterileceği yalnızca durum adına bakar; kararı yine modül verir.
        public Visibility GirisGorunur => Durum == "ONAYLI" ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CikisGorunur => Durum == "KULLANIMDA" ? Visibility.Visible : Visibility.Collapsed;
        public Visibility IptalGorunur => Durum == "ONAYLI" ? Visibility.Visible : Visibility.Collapsed;
    }

    private sealed record BeklemeSatiri(string Id, string Kaynak, string Baslangic, string Bitis, string KayitSaati);
}
