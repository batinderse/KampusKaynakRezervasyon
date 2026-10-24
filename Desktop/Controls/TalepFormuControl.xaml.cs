using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public partial class TalepFormuControl : UserControl, INotifyPropertyChanged
{
    private readonly ObservableCollection<TalepKalemi> _kalemler = [];
    private RezervasyonSistemi? _sistem;
    private bool _hazirlaniyor;
    private bool _onizlemeYapildi;
    private bool _kullaniciSecimiGuncelleniyor;

    public IReadOnlyList<KaynakSecenegi> Kaynaklar => _sistem?.Veri.Kaynaklar
        .Select(k => new KaynakSecenegi(k.Id, $"{k.Ad} ({k.Id})")).ToList() ?? [];
    public IReadOnlyList<string> SaatSecenekleri { get; } = Enumerable.Range(0, 96)
        .Select(i => TimeSpan.FromMinutes(i * 15).ToString(@"hh\:mm", CultureInfo.InvariantCulture)).ToList();
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<string?>? KullaniciSecimiDegisti;
    public event Action<DateTime, string>? TalepOnaylandi;
    public string? SeciliKullaniciId => CmbKullanici.SelectedValue?.ToString();

    public void KullaniciSec(string? id)
    {
        if (id is null || !(_sistem?.Veri.Kullanicilar.Any(k => k.Id == id) ?? false)) return;
        _kullaniciSecimiGuncelleniyor = true;
        CmbKullanici.SelectedValue = id;
        _kullaniciSecimiGuncelleniyor = false;
        BakiyeGuncelle();
    }

    public TalepFormuControl()
    {
        InitializeComponent();
        ItemsKalemler.ItemsSource = _kalemler;
        _kalemler.Add(new TalepKalemi());
    }

    public void Bagla(RezervasyonSistemi sistem, bool yeniBaslangic = false)
    {
        _sistem = sistem;
        _hazirlaniyor = true;
        var seciliKullanici = yeniBaslangic ? null : CmbKullanici.SelectedValue?.ToString();
        if (yeniBaslangic)
        {
            RbTekil.IsChecked = true;
            _kalemler.Clear();
            _kalemler.Add(YeniTalepKalemi());
        }
        CmbKullanici.ItemsSource = sistem.Veri.Kullanicilar.Select(k => new KullaniciSecenegi(k.Id, $"{k.Ad} ({k.Id} • {k.Rol})")).ToList();
        CmbKullanici.SelectedValue = seciliKullanici is not null && sistem.Veri.Kullanicilar.Any(k => k.Id == seciliKullanici)
            ? seciliKullanici
            : sistem.Veri.Kullanicilar.FirstOrDefault()?.Id;
        foreach (var kalem in _kalemler)
        {
            kalem.KaynakId ??= sistem.Veri.Kaynaklar.FirstOrDefault()?.Id;
            if (kalem.BaslangicTarihi is null || string.IsNullOrWhiteSpace(kalem.BaslangicSaati) || kalem.BitisTarihi is null || string.IsNullOrWhiteSpace(kalem.BitisSaati))
            {
                var varsayilan = YeniTalepKalemi();
                kalem.BaslangicTarihi = varsayilan.BaslangicTarihi;
                kalem.BaslangicSaati = varsayilan.BaslangicSaati;
                kalem.BitisTarihi = varsayilan.BitisTarihi;
                kalem.BitisSaati = varsayilan.BitisSaati;
            }
        }
        _hazirlaniyor = false;
        OnizlemeyiTemizle();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Kaynaklar)));
        GirdileriGuncelle();
        BakiyeGuncelle();
    }

    private bool PaketMi => RbPaket.IsChecked == true;

    private void TalepTuruDegisti(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        if (!PaketMi && _kalemler.Count > 1)
            while (_kalemler.Count > 1) _kalemler.RemoveAt(_kalemler.Count - 1);
        if (PaketMi && _kalemler.Count < 2) _kalemler.Add(YeniTalepKalemi());
        OnizlemeyiTemizle();
        GirdileriGuncelle();
    }

    private void GirdiDegisti(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TalepKalemi kalem, Name: not "CmbKaynak" }) kalem.Varsayilan = false;
        if (ReferenceEquals(sender, CmbKullanici))
        {
            BakiyeGuncelle();
            if (!_kullaniciSecimiGuncelleniyor) KullaniciSecimiDegisti?.Invoke(SeciliKullaniciId);
        }
        if (!_hazirlaniyor) OnizlemeyiTemizle();
    }

    private void SatirMetniDegisti(object sender, TextChangedEventArgs e)
    {
        if (!_hazirlaniyor) OnizlemeyiTemizle();
    }

    private void TarihDegisti(object sender, RoutedEventArgs e)
    {
        if (sender is DatePicker datePicker && datePicker.DataContext is TalepKalemi satir && datePicker.SelectedDate is DateTime yeniTarih)
        {
            if (datePicker.Name == "DpBaslangic")
            {
                var eskiBaslangic = satir.BaslangicTarihi;
                if (eskiBaslangic.HasValue && satir.BitisTarihi.HasValue)
                    satir.BitisTarihi = yeniTarih.AddDays((satir.BitisTarihi.Value.Date - eskiBaslangic.Value.Date).Days);
                satir.BaslangicTarihi = yeniTarih;
            }
            satir.Varsayilan = false;
        }
        if (!_hazirlaniyor) OnizlemeyiTemizle();
    }

    private void SaatYazildi(object sender, KeyEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TalepKalemi kalem }) kalem.Varsayilan = false;
        if (!_hazirlaniyor) OnizlemeyiTemizle();
    }

    private void KalemEkle_Click(object sender, RoutedEventArgs e)
    {
        _kalemler.Add(YeniTalepKalemi());
        OnizlemeyiTemizle();
        GirdileriGuncelle();
    }

    private void KalemSil_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TalepKalemi { SilinebilirMi: true } kalem })
            _kalemler.Remove(kalem);
        OnizlemeyiTemizle();
        GirdileriGuncelle();
    }

    private void GirdileriGuncelle()
    {
        if (!IsInitialized) return;
        BtnKalemEkle.Visibility = PaketMi ? Visibility.Visible : Visibility.Collapsed;
        BtnKalemEkle.IsEnabled = _kalemler.Count < 4;
        for (var i = 0; i < _kalemler.Count; i++)
        {
            _kalemler[i].SiraMetni = $"Kalem {i + 1}";
            _kalemler[i].SilinebilirMi = _kalemler.Count > (PaketMi ? 2 : 1);
        }
    }

    private void FiyatOnizle_Click(object sender, RoutedEventArgs e)
    {
        if (!GirdiDogrula(out var kullanici, out var talepler, out var hata)) { SonucuGoster(hata, false); return; }
        _onizlemeYapildi = false;
        BtnTalepGonder.IsEnabled = false;
        if (PaketMi && talepler.Count == 0)
        {
            var red = Komut("paket", new { kullanici, kalemler = Array.Empty<object>() });
            OnizlemeHazir();
            SonucuGoster(HataMetni(red), false);
            return;
        }
        var fiyatlar = new List<int>();
        for (var i = 0; i < talepler.Count; i++)
        {
            var sonuc = Komut("fiyat", new { kullanici, kaynak = talepler[i].KaynakId, baslangic = talepler[i].Baslangic, bitis = talepler[i].Bitis });
            if (!Basarili(sonuc))
            {
                OnizlemeHazir();
                SonucuGoster(HataMetni(sonuc), false);
                return;
            }
            fiyatlar.Add(Convert.ToInt32(sonuc["ucret"]));
        }
        int toplam = fiyatlar.Sum();
        int bakiye = _sistem!.Bakiyeler[kullanici];
        OnizlemeHazir();
        SonucuGoster($"Tahmini toplam: {toplam} KP • Mevcut bakiye: {bakiye} KP • İşlem sonrası: {bakiye - toplam} KP", true,
            talepler.Select((t, i) => $"Kalem {i + 1}: {t.KaynakId} • {t.Baslangic}–{t.Bitis} • {fiyatlar[i]} KP"),
            "Fiyat komutu önizlemesi; talebin son kararını rezervasyon modülü verir.");
    }

    private void TalepGonder_Click(object sender, RoutedEventArgs e)
    {
        if (!_onizlemeYapildi)
        {
            SonucuGoster("Talep göndermeden önce fiyatı önizleyin.", false);
            return;
        }
        if (!GirdiDogrula(out var kullanici, out var talepler, out var hata)) { SonucuGoster(hata, false); return; }
        var sonuc = PaketMi
            ? Komut("paket", new { kullanici, kalemler = talepler.Select(t => new { kaynak = t.KaynakId, baslangic = t.Baslangic, bitis = t.Bitis }).ToArray() })
            : Komut("rezervasyon", new { kullanici, kaynak = talepler[0].KaynakId, baslangic = talepler[0].Baslangic, bitis = talepler[0].Bitis });
        if (!Basarili(sonuc))
        {
            var kod = sonuc.GetValueOrDefault("kod")?.ToString() ?? "BILINMEYEN_HATA";
            var detaylar = new List<string>();
            if (sonuc.TryGetValue("kalemler", out var kalemler) && kalemler is IEnumerable<Dictionary<string, object?>> items)
            {
                foreach (var item in items)
                {
                    var sira = Convert.ToInt32(item.GetValueOrDefault("sira")) + 1;
                    var durum = item.GetValueOrDefault("durum")?.ToString() ?? "RED";
                    var kalemKodu = item.GetValueOrDefault("kod")?.ToString();
                    detaylar.Add(durum == "TAMAM"
                        ? $"✓ Kalem {sira}: Bu kalem tek başına uygun; paket bütünüyle reddedildi."
                        : $"✕ Kalem {sira}: {kalemKodu ?? "RED"} — {HataSozlugu.Aciklama(kalemKodu ?? "", "Kalem doğrulamadan geçemedi.")}");
                }
            }
            SonucuGoster($"{kod}: {HataSozlugu.Aciklama(kod, "Talep işlenemedi.")}", false, detaylar);
            BtnBeklemeKaydi.Visibility = !PaketMi && kod is "KESISME" or "HAZIRLIK_IHLALI"
                ? Visibility.Visible
                : Visibility.Collapsed;
            return;
        }
        int ucret = Convert.ToInt32(sonuc.GetValueOrDefault(PaketMi ? "toplam" : "ucret"));
        int yeniBakiye = Convert.ToInt32(sonuc["bakiye"]);
        var baslik = PaketMi
            ? $"Paket {sonuc["paket_id"]} onaylandı • Toplam kesinti {ucret} KP • Yeni bakiye {yeniBakiye} KP"
            : $"Rezervasyon {sonuc["rezervasyon_id"]} onaylandı • Kesilen ücret {ucret} KP • Yeni bakiye {yeniBakiye} KP";
        var olusanIdler = new List<string>();
        if (PaketMi && sonuc.TryGetValue("rezervasyonlar", out var ids) && ids is IEnumerable<object> rezervasyonlar)
            olusanIdler.AddRange(rezervasyonlar.Select(x => x.ToString()!));
        else if (!PaketMi) olusanIdler.Add(sonuc["rezervasyon_id"]!.ToString()!);
        // Oluşan her rezervasyon, giriş/çıkış/iptal düğmeleriyle birlikte sonuç kartında görünür.
        SonucuGoster(baslik, true, null, "Rezervasyon modülü talebi kabul etti.", olusanIdler);
        _onizlemeYapildi = false;
        BtnTalepGonder.IsEnabled = false;
        _sistemGuncellendi?.Invoke();
        var takvimBildirimi = PaketMi
            ? $"{baslik} • Rezervasyonlar: {string.Join(", ", olusanIdler)}"
            : baslik;
        var ilkRezervasyonGunu = olusanIdler
            .Select(id => _sistem!.Rezervasyonlar.FirstOrDefault(r => r.Id == id)?.Baslangic)
            .FirstOrDefault(zaman => zaman.HasValue)?.Date ?? _sistem!.SimuleSaat.Date;
        TalepOnaylandi?.Invoke(ilkRezervasyonGunu, takvimBildirimi);
    }

    private Action? _sistemGuncellendi;
    public event Action? SistemGuncellendi { add => _sistemGuncellendi += value; remove => _sistemGuncellendi -= value; }

    private void BeklemeKaydi_Click(object sender, RoutedEventArgs e)
    {
        if (!GirdiDogrula(out var kullanici, out var talepler, out var hata))
        {
            SonucuGoster(hata, false);
            return;
        }

        var talep = talepler[0];
        var sonuc = Komut("bekleme", new { kullanici, kaynak = talep.KaynakId, baslangic = talep.Baslangic, bitis = talep.Bitis });
        if (Basarili(sonuc))
        {
            SonucuGoster($"Bekleme kaydı {sonuc["bekleme_id"]} oluşturuldu • Sıranız: {sonuc["sira"]}", true);
            _onizlemeYapildi = false;
            BtnTalepGonder.IsEnabled = false;
            _sistemGuncellendi?.Invoke();
        }
        else
        {
            SonucuGoster(HataMetni(sonuc), false);
        }
    }

    private bool GirdiDogrula(out string kullanici, out List<TalepKalemi> talepler, out string hata)
    {
        kullanici = CmbKullanici.SelectedValue?.ToString() ?? "";
        talepler = _kalemler.ToList();
        hata = "";
        if (_sistem is null) { hata = "Önce başlangıç dosyası yükleyin."; return false; }
        if (!PaketMi && talepler.Count == 0)
        {
            _kalemler.Add(YeniTalepKalemi());
            talepler = _kalemler.ToList();
        }
        return true;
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
        return $"{kod}: {HataSozlugu.Aciklama(kod, "Talep doğrulanamadı.")}";
    }

    private void SonucuGoster(string baslik, bool basarili, IEnumerable<string>? satirlar = null, string? aciklama = null,
        IEnumerable<string>? rezervasyonIdleri = null)
    {
        PnlSonuc.Visibility = Visibility.Visible;
        TxtEylemSonuc.Visibility = Visibility.Collapsed;
        BtnBeklemeKaydi.Visibility = Visibility.Collapsed;
        PnlSonuc.Background = new SolidColorBrush(basarili ? Color.FromRgb(232, 245, 233) : Color.FromRgb(255, 235, 238));
        TxtSonucBaslik.Text = baslik;
        TxtSonucBaslik.Foreground = new SolidColorBrush(basarili ? Color.FromRgb(27, 94, 32) : Color.FromRgb(183, 28, 28));
        TxtSonucAciklama.Text = aciklama ?? "Modül sonucu ve varsa paket kalemlerinin ayrıntıları aşağıda gösterilir.";
        if (rezervasyonIdleri is not null)
        {
            ItemsSonucKalemleri.ItemsSource = rezervasyonIdleri.Select(EylemSatiriOlustur).ToList();
            return;
        }

        ItemsSonucKalemleri.ItemsSource = (satirlar ?? []).Select(text => new TextBlock
        {
            Text = text,
            Margin = new Thickness(0, 2, 0, 2),
            Foreground = new SolidColorBrush(text.Contains("RED", StringComparison.Ordinal) || text.Contains("✕", StringComparison.Ordinal)
                ? Color.FromRgb(183, 28, 28)
                : Color.FromRgb(27, 94, 32))
        }).ToList();
    }

    // ---- Oluşan rezervasyonlar için yerinde eylem satırları ----

    private UIElement EylemSatiriOlustur(string rezervasyonId)
    {
        var satir = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
        satir.Children.Add(new TextBlock { VerticalAlignment = VerticalAlignment.Center, MinWidth = 170, Margin = new Thickness(0, 0, 12, 0) });
        EylemSatiriniGuncelle(satir, rezervasyonId);
        return satir;
    }

    // Satırın metnini ve düğmelerini rezervasyonun güncel durumuna göre yeniden kurar.
    private void EylemSatiriniGuncelle(StackPanel satir, string rezervasyonId)
    {
        var durum = _sistem?.Rezervasyonlar.FirstOrDefault(r => r.Id == rezervasyonId)?.Durum ?? "?";
        var metin = (TextBlock)satir.Children[0];
        metin.Text = durum switch
        {
            "ONAYLI" => $"✓ {rezervasyonId}: Onaylandı",
            "KULLANIMDA" => $"▶ {rezervasyonId}: Kullanımda",
            "TAMAMLANDI" => $"✓ {rezervasyonId}: Tamamlandı",
            "IPTAL" => $"✕ {rezervasyonId}: İptal edildi",
            _ => $"{rezervasyonId}: {durum}"
        };
        metin.Foreground = new SolidColorBrush(durum == "IPTAL" ? Color.FromRgb(183, 28, 28) : Color.FromRgb(27, 94, 32));

        while (satir.Children.Count > 1) satir.Children.RemoveAt(1);
        if (durum == "ONAYLI")
        {
            EylemDugmesiEkle(satir, rezervasyonId, "Giriş", RezervasyonEylemi.Giris);
            EylemDugmesiEkle(satir, rezervasyonId, "İptal", RezervasyonEylemi.Iptal);
        }
        else if (durum == "KULLANIMDA")
        {
            EylemDugmesiEkle(satir, rezervasyonId, "Çıkış", RezervasyonEylemi.Cikis);
        }
    }

    private void EylemDugmesiEkle(StackPanel satir, string rezervasyonId, string metin, RezervasyonEylemi eylem)
    {
        var dugme = new Button
        {
            Content = metin,
            Style = TryFindResource("MaterialDesignOutlinedButton") as Style,
            Height = 28,
            Padding = new Thickness(10, 0, 10, 0),
            FontSize = 12,
            Margin = new Thickness(0, 0, 6, 0)
        };
        dugme.Click += (_, _) => RezervasyonEylemiCalistir(satir, rezervasyonId, eylem);
        satir.Children.Add(dugme);
    }

    private void RezervasyonEylemiCalistir(StackPanel satir, string rezervasyonId, RezervasyonEylemi eylem)
    {
        if (_sistem is null) return;

        var sonuc = RezervasyonEylemleri.Calistir(_sistem, eylem, rezervasyonId);
        TxtEylemSonuc.Text = sonuc.Mesaj;
        TxtEylemSonuc.Foreground = new SolidColorBrush(sonuc.Basarili ? Color.FromRgb(27, 94, 32) : Color.FromRgb(183, 28, 28));
        TxtEylemSonuc.Visibility = Visibility.Visible;
        EylemSatiriniGuncelle(satir, rezervasyonId);
        if (sonuc.Basarili) _sistemGuncellendi?.Invoke();
    }

    private void OnizlemeyiTemizle()
    {
        _onizlemeYapildi = false;
        if (IsInitialized) BtnTalepGonder.IsEnabled = false;
        if (PnlSonuc is not null) PnlSonuc.Visibility = Visibility.Collapsed;
    }

    private void OnizlemeHazir()
    {
        _onizlemeYapildi = true;
        BtnTalepGonder.IsEnabled = true;
    }

    private void BakiyeGuncelle()
    {
        if (TxtSeciliBakiye is null) return;
        var id = SeciliKullaniciId;
        var kullanici = _sistem?.Veri.Kullanicilar.FirstOrDefault(k => k.Id == id);
        TxtSeciliBakiye.Text = kullanici is null ? "" : $"Güncel bakiye: {_sistem!.Bakiyeler.GetValueOrDefault(id!, kullanici.Bakiye)} KP";
    }

    public void BakiyePaneliniYenile() => BakiyeGuncelle();

    public void SimuleSaatDegisti()
    {
        if (_sistem is null) return;
        var degisti = false;
        foreach (var kalem in _kalemler.Where(k => k.Varsayilan))
        {
            var varsayilan = YeniTalepKalemi();
            kalem.BaslangicTarihi = varsayilan.BaslangicTarihi;
            kalem.BaslangicSaati = varsayilan.BaslangicSaati;
            kalem.BitisTarihi = varsayilan.BitisTarihi;
            kalem.BitisSaati = varsayilan.BitisSaati;
            degisti = true;
        }
        if (degisti) OnizlemeyiTemizle();
    }
    public sealed class TalepKalemi : INotifyPropertyChanged
    {
        private string _siraMetni = "Kalem 1";
        private bool _silinebilirMi;
        public event PropertyChangedEventHandler? PropertyChanged;
        public string SiraMetni { get => _siraMetni; set { _siraMetni = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SiraMetni))); } }
        public bool SilinebilirMi { get => _silinebilirMi; set { _silinebilirMi = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SilinebilirMi))); } }
        public bool Varsayilan { get; set; } = true;
        public string? KaynakId { get; set; }
        public DateTime? BaslangicTarihi { get; set; }
        public string BaslangicSaati { get; set; } = "";
        public DateTime? BitisTarihi { get; set; }
        public string BitisSaati { get; set; } = "";
        public string Baslangic => BaslangicTarihi.HasValue && !string.IsNullOrWhiteSpace(BaslangicSaati)
            ? $"{BaslangicTarihi.Value:yyyy-MM-dd}T{BaslangicSaati}"
            : "";
        public string Bitis => BitisTarihi.HasValue && !string.IsNullOrWhiteSpace(BitisSaati)
            ? $"{BitisTarihi.Value:yyyy-MM-dd}T{BitisSaati}"
            : "";
    }
    public sealed record KaynakSecenegi(string Id, string GorunenAd);
    private sealed record KullaniciSecenegi(string Id, string GorunenAd);

    private TalepKalemi YeniTalepKalemi()
    {
        var baslangic = _sistem?.SimuleSaat ?? DateTime.Today.AddHours(8);
        var adimTik = TimeSpan.FromMinutes(15).Ticks;
        var yuvarlanmisTik = ((baslangic.TimeOfDay.Ticks + adimTik - 1) / adimTik) * adimTik;
        baslangic = baslangic.Date.AddTicks(yuvarlanmisTik);
        return new TalepKalemi
        {
            KaynakId = _sistem?.Veri.Kaynaklar.FirstOrDefault()?.Id,
            BaslangicTarihi = baslangic.Date,
            BaslangicSaati = baslangic.ToString("HH:mm", CultureInfo.InvariantCulture),
            BitisTarihi = baslangic.AddHours(1).Date,
            BitisSaati = baslangic.AddHours(1).ToString("HH:mm", CultureInfo.InvariantCulture)
        };
    }
}
