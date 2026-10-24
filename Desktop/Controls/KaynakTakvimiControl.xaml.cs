using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;
using KampusKaynakRezervasyon.Desktop.Models;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public partial class KaynakTakvimiControl : UserControl
{
    private static readonly CultureInfo TrKultur = new("tr-TR");

    public RezervasyonSistemi? Sistem { get; private set; }
    public DateTime SecilenGun { get; private set; } = DateTime.Today;
    public TakvimOgesi? SeciliOge { get; private set; }

    // Dışarıya durum değişikliği ve bildirim göndermek için olaylar
    public event Action<string, bool>? BildirimGonderildi; // (mesaj, basariliMi)
    public event Action? SistemGuncellendi;

    // Renk Fırçaları
    private readonly Brush _fircaOnayliArka = new SolidColorBrush(Color.FromRgb(227, 242, 253));
    private readonly Brush _fircaOnayliKenar = new SolidColorBrush(Color.FromRgb(25, 118, 210));
    private readonly Brush _fircaOnayliMetin = new SolidColorBrush(Color.FromRgb(13, 71, 161));

    private readonly Brush _fircaKullanimdaArka = new SolidColorBrush(Color.FromRgb(232, 245, 233));
    private readonly Brush _fircaKullanimdaKenar = new SolidColorBrush(Color.FromRgb(46, 125, 50));
    private readonly Brush _fircaKullanimdaMetin = new SolidColorBrush(Color.FromRgb(27, 94, 32));

    private readonly Brush _fircaTamamlandiArka = new SolidColorBrush(Color.FromRgb(236, 239, 241));
    private readonly Brush _fircaTamamlandiKenar = new SolidColorBrush(Color.FromRgb(120, 144, 156));
    private readonly Brush _fircaTamamlandiMetin = new SolidColorBrush(Color.FromRgb(55, 71, 79));

    private readonly Brush _fircaIptalArka = new SolidColorBrush(Color.FromRgb(255, 243, 224));
    private readonly Brush _fircaIptalKenar = new SolidColorBrush(Color.FromRgb(230, 81, 0));
    private readonly Brush _fircaIptalMetin = new SolidColorBrush(Color.FromRgb(191, 54, 12));

    private readonly Brush _fircaGelmediArka = new SolidColorBrush(Color.FromRgb(255, 235, 238));
    private readonly Brush _fircaGelmediKenar = new SolidColorBrush(Color.FromRgb(198, 40, 40));
    private readonly Brush _fircaGelmediMetin = new SolidColorBrush(Color.FromRgb(183, 28, 28));

    private readonly Brush _fircaBakimArka = new SolidColorBrush(Color.FromRgb(255, 248, 225));
    private readonly Brush _fircaBakimKenar = new SolidColorBrush(Color.FromRgb(245, 127, 23));
    private readonly Brush _fircaBakimMetin = new SolidColorBrush(Color.FromRgb(230, 81, 0));

    private readonly Brush _fircaHazirlikArka = new SolidColorBrush(Color.FromRgb(243, 229, 245));
    private readonly Brush _fircaHazirlikKenar = new SolidColorBrush(Color.FromRgb(142, 36, 170));
    private readonly Brush _fircaHazirlikMetin = new SolidColorBrush(Color.FromRgb(123, 31, 162));

    private readonly Brush _fircaSaatCizgisi = new SolidColorBrush(Color.FromRgb(211, 47, 47));

    private bool _yuklendi;
    private bool _filtreGuncelleniyor;
    private const string TumuMetni = "Tümü";

    public KaynakTakvimiControl()
    {
        InitializeComponent();
        _yuklendi = true;
        Loaded += (_, _) =>
        {
            TakvimiYenile();
        };
    }

    /// <param name="yeniBaslangic">
    /// Yeni başlangıç dosyası yüklendiğinde true: gün, seçim, filtre ve arama sıfırlanır.
    /// Tanım eklendiğinde (yeni kaynak/kullanıcı) false: gün ve seçim korunur, yalnızca yenilenir.
    /// </param>
    public void Bagla(RezervasyonSistemi sistem, bool yeniBaslangic = false)
    {
        _yuklendi = true;
        Sistem = sistem;

        _filtreGuncelleniyor = true;
        if (yeniBaslangic)
        {
            TxtKaynakAra.Text = "";
        }
        KaynakTuruFiltreSecenekleriniDoldur(yeniBaslangic);
        _filtreGuncelleniyor = false;

        if (yeniBaslangic)
        {
            SecilenGun = sistem.SimuleSaat.Date;
            DpTarihSecici.SelectedDate = SecilenGun;
            SeciliOge = null;
            PanelBildirimiGizle();
        }

        SecimPaneliniGuncelle();
        TakvimiYenile();
    }

    /// <summary>Takvim dışındaki bir yerden (kullanıcı paneli, talep formu) durum değiştiğinde çağrılır.</summary>
    public void DurumuYenile()
    {
        TakvimiYenile();
        SecimPaneliniGuncelle();
    }

    // Kaynak türü filtresi başlangıç dosyasındaki türlerden gelir; kodda sabit tür adı yoktur.
    private void KaynakTuruFiltreSecenekleriniDoldur(bool secimiSifirla)
    {
        var onceki = secimiSifirla ? null : CmbKaynakTuruFiltre.SelectedItem as string;
        var secenekler = new List<string> { TumuMetni };
        if (Sistem is not null)
        {
            secenekler.AddRange(Sistem.Veri.KaynakTurleri.Keys);
        }

        CmbKaynakTuruFiltre.ItemsSource = secenekler;
        CmbKaynakTuruFiltre.SelectedItem = onceki is not null && secenekler.Contains(onceki) ? onceki : TumuMetni;
    }

    public void TakvimiYenile()
    {
        if (Sistem == null || !_yuklendi)
            return;

        TxtSecilenGunBaslik.Text = SecilenGun.ToString("d MMMM yyyy, dddd", TrKultur);
        TxtSimuleSaatGosterge.Text = Sistem.SimuleSaat.ToString("yyyy-MM-dd HH:mm");
        TxtOzetTarihMetni.Text = SecilenGun.ToString("d MMMM yyyy, dddd", TrKultur);

        // Saat başlıklarını çiz
        SaatBasliklariniCiz();

        // Kaynak satırlarını oluştur ve çiz
        KaynakSatirlariniOlustur();

        // Günlük özeti güncelle
        GunlukOzetiGuncelle();
    }

    private void SaatBasliklariniCiz()
    {
        CnvSaatBasliklari.Children.Clear();
        var width = CnvSaatBasliklari.ActualWidth;
        if (width <= 10)
            return;

        // 08:00 - 22:00 = 14 saat = 840 dakika
        const double toplamDakika = 840.0;

        for (int saat = 8; saat <= 22; saat++)
        {
            var dakika = (saat - 8) * 60;
            var x = (dakika / toplamDakika) * width;

            // Saat dikey çizgi işareti
            var line = new Line
            {
                X1 = x,
                Y1 = 20,
                X2 = x,
                Y2 = 38,
                Stroke = new SolidColorBrush(Color.FromRgb(176, 190, 197)),
                StrokeThickness = 1.5
            };
            CnvSaatBasliklari.Children.Add(line);

            // Saat etiketi
            var tb = new TextBlock
            {
                Text = $"{saat:00}:00",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(51, 65, 85))
            };
            Canvas.SetLeft(tb, Math.Max(2, x - 16));
            Canvas.SetTop(tb, 3);
            CnvSaatBasliklari.Children.Add(tb);

            // 15, 30, 45 dakikalık ara çizgiler
            if (saat < 22)
            {
                for (int adim = 15; adim < 60; adim += 15)
                {
                    var adimDakika = dakika + adim;
                    var adimX = (adimDakika / toplamDakika) * width;
                    var adimLine = new Line
                    {
                        X1 = adimX,
                        Y1 = adim == 30 ? 25 : 30,
                        X2 = adimX,
                        Y2 = 38,
                        Stroke = new SolidColorBrush(Color.FromRgb(207, 216, 220)),
                        StrokeThickness = adim == 30 ? 1.0 : 0.6
                    };
                    CnvSaatBasliklari.Children.Add(adimLine);
                }
            }
        }

        // Eğer seçilen gün simüle gün ise, başlıkta simüle saat iğnesi göster
        if (SecilenGun.Date == Sistem!.SimuleSaat.Date)
        {
            var simuleDakika = (Sistem.SimuleSaat.TimeOfDay - TimeSpan.FromHours(8)).TotalMinutes;
            if (simuleDakika >= 0 && simuleDakika <= toplamDakika)
            {
                var simuleX = (simuleDakika / toplamDakika) * width;

                // Simüle saat başlık oku ve rozeti
                var badge = new Border
                {
                    Background = _fircaSaatCizgisi,
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(4, 1, 4, 1)
                };
                var badgeText = new TextBlock
                {
                    Text = $"▼ {Sistem.SimuleSaat:HH:mm}",
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                };
                badge.Child = badgeText;
                Canvas.SetLeft(badge, Math.Max(0, simuleX - 25));
                Canvas.SetTop(badge, 18);
                CnvSaatBasliklari.Children.Add(badge);
            }
        }
    }

    private void KaynakSatirlariniOlustur()
    {
        PnlKaynakSatirlari.Children.Clear();
        if (Sistem == null)
            return;

        var secilenTur = CmbKaynakTuruFiltre.SelectedItem as string;
        var aramaMetni = TxtKaynakAra.Text?.Trim().ToLowerInvariant() ?? "";

        var filtrelenmisKaynaklar = Sistem.Veri.Kaynaklar.Where(k =>
        {
            if (!string.IsNullOrEmpty(secilenTur) && secilenTur != TumuMetni && k.Tur != secilenTur)
                return false;
            if (!string.IsNullOrEmpty(aramaMetni))
            {
                var adUygun = k.Ad.ToLowerInvariant().Contains(aramaMetni);
                var idUygun = k.Id.ToLowerInvariant().Contains(aramaMetni);
                if (!adUygun && !idUygun)
                    return false;
            }
            return true;
        }).ToList();

        TxtFiltreliKaynakSayisi.Text = $"({filtrelenmisKaynaklar.Count})";

        foreach (var kaynak in filtrelenmisKaynaklar)
        {
            Sistem.Veri.KaynakTurleri.TryGetValue(kaynak.Tur, out var kaynakTuru);
            var satirModeli = SatirVerisiniHazirla(kaynak, kaynakTuru);
            var satirElemani = SatirGorseliniOlustur(satirModeli);
            PnlKaynakSatirlari.Children.Add(satirElemani);
        }
    }

    private KaynakSatirModeli SatirVerisiniHazirla(Kaynak kaynak, KaynakTuru? kaynakTuru)
    {
        var model = new KaynakSatirModeli
        {
            Kaynak = kaynak,
            KaynakTuru = kaynakTuru
        };

        var gunBaslangic = SecilenGun.Date.AddHours(8);
        var gunBitis = SecilenGun.Date.AddHours(22);

        // 1. Bakım Pencereleri
        foreach (var (bakim, bakimIndeksi) in Sistem!.Veri.BakimPencereleri
                     .Where(b => b.Kaynak == kaynak.Id)
                     .Select((bakim, indeks) => (bakim, indeks)))
        {
            if (bakim.Baslangic < gunBitis && bakim.Bitis > gunBaslangic)
            {
                var gBaslangic = bakim.Baslangic < gunBaslangic ? gunBaslangic : bakim.Baslangic;
                var gBitis = bakim.Bitis > gunBitis ? gunBitis : bakim.Bitis;
                var ogeId = $"bakim-{kaynak.Id}-{bakim.Baslangic:yyyyMMddHHmm}-{bakim.Bitis:yyyyMMddHHmm}-{bakimIndeksi}";
                var seciliMi = SeciliOge != null && SeciliOge.Id == ogeId && SeciliOge.Tur == TakvimOgeTuru.Bakim;

                var bakimOgesi = new TakvimOgesi
                {
                    Id = ogeId,
                    Tur = TakvimOgeTuru.Bakim,
                    KaynakId = kaynak.Id,
                    Baslangic = bakim.Baslangic,
                    Bitis = bakim.Bitis,
                    GorunenBaslangic = gBaslangic,
                    GorunenBitis = gBitis,
                    Durum = "BAKIM",
                    Baslik = "🔧 BAKIM",
                    AltBaslik = $"{bakim.Baslangic:HH:mm}-{bakim.Bitis:HH:mm}",
                    DetayMetni = $"Sistem Bakım Penceresi ({kaynak.Ad})",
                    ArkaplanRengi = _fircaBakimArka,
                    KenarlikRengi = _fircaBakimKenar,
                    MetinRengi = _fircaBakimMetin,
                    VurguRengi = _fircaBakimKenar,
                    IkonTuru = PackIconKind.Wrench,
                    IsSelected = seciliMi,
                    OrijinalBakim = bakim
                };

                if (seciliMi)
                {
                    SeciliOge = bakimOgesi;
                }

                model.Ogeler.Add(bakimOgesi);
            }
        }

        // 2. Rezervasyonlar
        foreach (var rez in Sistem.Rezervasyonlar.Where(r => r.KaynakId == kaynak.Id))
        {
            if (rez.Baslangic < gunBitis && rez.Bitis > gunBaslangic)
            {
                var gBaslangic = rez.Baslangic < gunBaslangic ? gunBaslangic : rez.Baslangic;
                var gBitis = rez.Bitis > gunBitis ? gunBitis : rez.Bitis;

                var kullanici = Sistem.Veri.Kullanicilar.FirstOrDefault(k => k.Id == rez.KullaniciId);
                var bakiye = Sistem.Bakiyeler.GetValueOrDefault(rez.KullaniciId, kullanici?.Bakiye ?? 0);
                var guvenilirlik = Sistem.Guvenilirlikler.GetValueOrDefault(rez.KullaniciId, kullanici?.Guvenilirlik ?? 100);

                var rezSeciliMi = SeciliOge != null && SeciliOge.Id == rez.Id && SeciliOge.Tur == TakvimOgeTuru.Rezervasyon;
                var oge = new TakvimOgesi
                {
                    Id = rez.Id,
                    Tur = TakvimOgeTuru.Rezervasyon,
                    KaynakId = kaynak.Id,
                    Baslangic = rez.Baslangic,
                    Bitis = rez.Bitis,
                    GorunenBaslangic = gBaslangic,
                    GorunenBitis = gBitis,
                    Durum = rez.Durum,
                    KullaniciId = rez.KullaniciId,
                    KullaniciAd = kullanici?.Ad ?? rez.KullaniciId,
                    KullaniciRol = kullanici?.Rol ?? "",
                    KullaniciBakiye = bakiye,
                    KullaniciGuvenilirlik = guvenilirlik,
                    Ucret = rez.Ucret,
                    PaketId = rez.PaketId,
                    Baslik = $"{rez.Id} • {kullanici?.Ad ?? rez.KullaniciId}",
                    AltBaslik = $"{rez.Baslangic:HH:mm}-{rez.Bitis:HH:mm} ({rez.Durum})",
                    IsSelected = rezSeciliMi,
                    OrijinalRezervasyon = rez
                };

                // Duruma göre renklendirme
                switch (rez.Durum)
                {
                    case "ONAYLI":
                        oge.ArkaplanRengi = _fircaOnayliArka;
                        oge.KenarlikRengi = _fircaOnayliKenar;
                        oge.MetinRengi = _fircaOnayliMetin;
                        oge.VurguRengi = _fircaOnayliKenar;
                        oge.IkonTuru = PackIconKind.CalendarCheckOutline;
                        break;

                    case "KULLANIMDA":
                        oge.ArkaplanRengi = _fircaKullanimdaArka;
                        oge.KenarlikRengi = _fircaKullanimdaKenar;
                        oge.MetinRengi = _fircaKullanimdaMetin;
                        oge.VurguRengi = _fircaKullanimdaKenar;
                        oge.IkonTuru = PackIconKind.PlayCircleOutline;
                        break;

                    case "TAMAMLANDI":
                        oge.ArkaplanRengi = _fircaTamamlandiArka;
                        oge.KenarlikRengi = _fircaTamamlandiKenar;
                        oge.MetinRengi = _fircaTamamlandiMetin;
                        oge.VurguRengi = _fircaTamamlandiKenar;
                        oge.IkonTuru = PackIconKind.CheckCircleOutline;
                        break;

                    case "IPTAL":
                        oge.ArkaplanRengi = _fircaIptalArka;
                        oge.KenarlikRengi = _fircaIptalKenar;
                        oge.MetinRengi = _fircaIptalMetin;
                        oge.VurguRengi = _fircaIptalKenar;
                        oge.KenarlikDeseni = [4, 2];
                        oge.IkonTuru = PackIconKind.Cancel;
                        oge.Baslik = $"{rez.Id} • [İPTAL] {kullanici?.Ad ?? rez.KullaniciId}";
                        break;

                    case "GELMEDI":
                        oge.ArkaplanRengi = _fircaGelmediArka;
                        oge.KenarlikRengi = _fircaGelmediKenar;
                        oge.MetinRengi = _fircaGelmediMetin;
                        oge.VurguRengi = _fircaGelmediKenar;
                        oge.KenarlikDeseni = [3, 2];
                        oge.IkonTuru = PackIconKind.AccountAlertOutline;
                        oge.Baslik = $"{rez.Id} • [GELMEDİ] {kullanici?.Ad ?? rez.KullaniciId}";
                        break;
                }

                if (rezSeciliMi)
                {
                    SeciliOge = oge;
                }

                model.Ogeler.Add(oge);

                // 3. Hazırlık Süresi (Eğer kaynak türünün hazırlık süresi varsa ve rezervasyon onaylı/kullanımda/tamamlandı ise)
                if (kaynakTuru is { HazirlikDakika: > 0 } && rez.Durum is "ONAYLI" or "KULLANIMDA" or "TAMAMLANDI")
                {
                    var hazirlikBaslangic = rez.Bitis;
                    var hazirlikBitis = rez.Bitis.AddMinutes(kaynakTuru.HazirlikDakika);

                    if (hazirlikBaslangic < gunBitis && hazirlikBitis > gunBaslangic)
                    {
                        var gHBaslangic = hazirlikBaslangic < gunBaslangic ? gunBaslangic : hazirlikBaslangic;
                        var gHBitis = hazirlikBitis > gunBitis ? gunBitis : hazirlikBitis;
                        var hazirlikId = $"hazirlik-{rez.Id}";
                        var hazirlikSeciliMi = SeciliOge != null && SeciliOge.Id == hazirlikId && SeciliOge.Tur == TakvimOgeTuru.Hazirlik;

                        var hazirlikOgesi = new TakvimOgesi
                        {
                            Id = hazirlikId,
                            Tur = TakvimOgeTuru.Hazirlik,
                            KaynakId = kaynak.Id,
                            Baslangic = hazirlikBaslangic,
                            Bitis = hazirlikBitis,
                            GorunenBaslangic = gHBaslangic,
                            GorunenBitis = gHBitis,
                            Durum = "HAZIRLIK",
                            BagliRezervasyonId = rez.Id,
                            Baslik = $"⏱ Hazırlık ({kaynakTuru.HazirlikDakika} dk)",
                            AltBaslik = $"{hazirlikBaslangic:HH:mm}-{hazirlikBitis:HH:mm}",
                            DetayMetni = $"{rez.Id} sonrası temizlik/soğuma süresi",
                            ArkaplanRengi = _fircaHazirlikArka,
                            KenarlikRengi = _fircaHazirlikKenar,
                            MetinRengi = _fircaHazirlikMetin,
                            VurguRengi = _fircaHazirlikKenar,
                            KenarlikDeseni = [2, 2],
                            IkonTuru = PackIconKind.ClockOutline,
                            IsSelected = hazirlikSeciliMi
                        };

                        if (hazirlikSeciliMi)
                        {
                            SeciliOge = hazirlikOgesi;
                        }

                        model.Ogeler.Add(hazirlikOgesi);
                    }
                }
            }
        }

        // =========================================================================
        // ÇAKIŞMA VE ALT SATIR ALGORİTMASI (Alt Satır / Multi-Lane Yerleşimi)
        // Aynı kaynakta İPTAL veya GELMEDİ durumundaki bir rezervasyon ile yeni bir
        // rezervasyon veya aralık çakıştığında üst üste binmeden alt satırda yer alır.
        // =========================================================================
        model.Ogeler = model.Ogeler
            .OrderBy(o => o.GorunenBaslangic)
            .ThenByDescending(o => o.GorunenBitis)
            .ToList();

        var seritBitisleri = new List<DateTime>();

        foreach (var oge in model.Ogeler)
        {
            var atandi = false;
            for (int s = 0; s < seritBitisleri.Count; s++)
            {
                if (seritBitisleri[s] <= oge.GorunenBaslangic)
                {
                    oge.SeritNo = s;
                    seritBitisleri[s] = oge.GorunenBitis;
                    atandi = true;
                    break;
                }
            }

            if (!atandi)
            {
                oge.SeritNo = seritBitisleri.Count;
                seritBitisleri.Add(oge.GorunenBitis);
            }
        }

        model.SeritSayisi = Math.Max(1, seritBitisleri.Count);

        // Çakışan öğeleri işaretle (Görsel gösterge için)
        if (model.SeritSayisi > 1)
        {
            foreach (var oge in model.Ogeler)
            {
                oge.CakismaVar = true;
            }
        }

        return model;
    }

    private FrameworkElement SatirGorseliniOlustur(KaynakSatirModeli model)
    {
        var satirGrid = new Grid
        {
            MinHeight = model.SatirYuksekligi,
            Margin = new Thickness(0, 0, 0, 1)
        };
        satirGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        satirGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // SOL SÜTUN: Kaynak Bilgi Kartı
        var kaynakKarti = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(207, 216, 220)),
            BorderThickness = new Thickness(0, 0, 1.5, 1),
            Padding = new Thickness(12, 6, 8, 6)
        };

        var spKaynak = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

        // Kaynak ID ve Adı
        var spBaslik = new StackPanel { Orientation = Orientation.Horizontal };
        var tbId = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(224, 231, 255)),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(5, 1, 5, 1),
            Margin = new Thickness(0, 0, 6, 0)
        };
        tbId.Child = new TextBlock
        {
            Text = model.Kaynak.Id,
            FontWeight = FontWeights.Bold,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(49, 46, 129))
        };
        spBaslik.Children.Add(tbId);

        var tbAd = new TextBlock
        {
            Text = model.Kaynak.Ad,
            FontWeight = FontWeights.Bold,
            FontSize = 12.5,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 130
        };
        spBaslik.Children.Add(tbAd);
        spKaynak.Children.Add(spBaslik);

        // Tür ve Hazırlık Bilgisi
        var spDetay = new WrapPanel { Margin = new Thickness(0, 3, 0, 0) };
        var turChip = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(4, 1, 4, 1),
            Margin = new Thickness(0, 0, 4, 2)
        };
        turChip.Child = new TextBlock
        {
            Text = model.Kaynak.Tur,
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105))
        };
        spDetay.Children.Add(turChip);

        if (model.KaynakTuru is { HazirlikDakika: > 0 })
        {
            var hazirlikChip = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(243, 229, 245)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(0, 0, 4, 2)
            };
            hazirlikChip.Child = new TextBlock
            {
                Text = $"⏱ {model.KaynakTuru.HazirlikDakika} dk",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(123, 31, 162))
            };
            spDetay.Children.Add(hazirlikChip);
        }

        if (model.CakismaMevcut)
        {
            var cakismaChip = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(255, 243, 224)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(0, 0, 4, 2),
                ToolTip = "Aynı aralıktaki İptal/Gelmedi ile yeni rezervasyon çakışması alt satıra yerleştirildi"
            };
            cakismaChip.Child = new TextBlock
            {
                Text = $"↕ {model.SeritSayisi} Alt Satır",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(230, 81, 0))
            };
            spDetay.Children.Add(cakismaChip);
        }

        spKaynak.Children.Add(spDetay);
        kaynakKarti.Child = spKaynak;
        Grid.SetColumn(kaynakKarti, 0);
        satirGrid.Children.Add(kaynakKarti);

        // SAĞ SÜTUN: Zaman Çizelgesi Canvas'ı
        var trackBorder = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            ClipToBounds = true
        };

        var trackCanvas = new Canvas
        {
            MinHeight = model.SatirYuksekligi,
            ClipToBounds = true
        };

        trackBorder.Child = trackCanvas;
        Grid.SetColumn(trackBorder, 1);
        satirGrid.Children.Add(trackBorder);

        // Canvas boyutu değiştiğinde veya çizildiğinde ızgara ve blokları yerleştir
        trackCanvas.Loaded += (_, _) => CizTrackIcerigi(trackCanvas, model);
        trackCanvas.SizeChanged += (_, _) => CizTrackIcerigi(trackCanvas, model);

        return satirGrid;
    }

    private void CizTrackIcerigi(Canvas canvas, KaynakSatirModeli model)
    {
        canvas.Children.Clear();
        var width = canvas.ActualWidth;
        var height = Math.Max(model.SatirYuksekligi, canvas.ActualHeight);
        if (width <= 10)
            return;

        const double toplamDakika = 840.0; // 08:00 - 22:00

        // 1. Izgara Çizgileri ve Saat Arka Planı (15 Dakikalık adımların ayırt edilmesi)
        for (int saat = 8; saat < 22; saat++)
        {
            var saatBasi = (saat - 8) * 60;
            var saatBasiX = (saatBasi / toplamDakika) * width;
            var saatSonuX = ((saatBasi + 60) / toplamDakika) * width;

            // Çift saatlerde çok hafif arka plan dolgusu (Okunabilirliği ve sütun takibini kolaylaştırır)
            if (saat % 2 == 0)
            {
                var bgRect = new Rectangle
                {
                    Width = saatSonuX - saatBasiX,
                    Height = height,
                    Fill = new SolidColorBrush(Color.FromArgb(24, 100, 116, 139))
                };
                Canvas.SetLeft(bgRect, saatBasiX);
                Canvas.SetTop(bgRect, 0);
                canvas.Children.Add(bgRect);
            }

            // Saat başı çizgisi
            var saatLine = new Line
            {
                X1 = saatBasiX,
                Y1 = 0,
                X2 = saatBasiX,
                Y2 = height,
                Stroke = new SolidColorBrush(Color.FromRgb(207, 216, 220)),
                StrokeThickness = 1.0
            };
            canvas.Children.Add(saatLine);

            // 15 dakikalık adımlar
            for (int adim = 15; adim < 60; adim += 15)
            {
                var adimDakika = saatBasi + adim;
                var adimX = (adimDakika / toplamDakika) * width;

                var adimLine = new Line
                {
                    X1 = adimX,
                    Y1 = 0,
                    X2 = adimX,
                    Y2 = height,
                    Stroke = adim == 30
                        ? new SolidColorBrush(Color.FromRgb(148, 163, 184))
                        : new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    StrokeThickness = adim == 30 ? 1.2 : 0.9,
                    StrokeDashArray = adim == 30 ? new DoubleCollection { 2, 2 } : new DoubleCollection { 1, 2 }
                };
                canvas.Children.Add(adimLine);
            }
        }

        // Bitiş çizgisi (22:00)
        var bitisLine = new Line
        {
            X1 = width - 1,
            Y1 = 0,
            X2 = width - 1,
            Y2 = height,
            Stroke = new SolidColorBrush(Color.FromRgb(207, 216, 220)),
            StrokeThickness = 1.0
        };
        canvas.Children.Add(bitisLine);

        // Çoklu şerit ayırıcı çizgileri (Eğer alt satırlar varsa)
        if (model.SeritSayisi > 1)
        {
            for (int s = 1; s < model.SeritSayisi; s++)
            {
                var y = s * 44.0;
                var seritAyirici = new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = width,
                    Y2 = y,
                    Stroke = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                    StrokeThickness = 1.0,
                    StrokeDashArray = [4, 4]
                };
                canvas.Children.Add(seritAyirici);
            }
        }

        // 2. Rezervasyon, Bakım ve Hazırlık Bloklarını Çiz
        foreach (var oge in model.Ogeler)
        {
            var basDakika = (oge.GorunenBaslangic.TimeOfDay - TimeSpan.FromHours(8)).TotalMinutes;
            var bitDakika = (oge.GorunenBitis.TimeOfDay - TimeSpan.FromHours(8)).TotalMinutes;

            basDakika = Math.Max(0, Math.Min(toplamDakika, basDakika));
            bitDakika = Math.Max(0, Math.Min(toplamDakika, bitDakika));
            var sureDakika = Math.Max(5, bitDakika - basDakika);

            var x = (basDakika / toplamDakika) * width;
            var ogeWidth = Math.Max(8.0, (sureDakika / toplamDakika) * width - 2.0); // 2px boşluk
            var y = oge.SeritNo * 44.0 + 4.0;
            const double ogeHeight = 36.0;

            var ogeKontrol = OlusturOgeKontrolu(oge, ogeWidth, ogeHeight);
            Canvas.SetLeft(ogeKontrol, x);
            Canvas.SetTop(ogeKontrol, y);
            canvas.Children.Add(ogeKontrol);
        }

        // 3. Simüle Saat Dikey Göstergesi (Kırmızı İğne Çizgisi)
        if (SecilenGun.Date == Sistem!.SimuleSaat.Date)
        {
            var simuleDakika = (Sistem.SimuleSaat.TimeOfDay - TimeSpan.FromHours(8)).TotalMinutes;
            if (simuleDakika >= 0 && simuleDakika <= toplamDakika)
            {
                var simuleX = (simuleDakika / toplamDakika) * width;
                var simuleCizgi = new Line
                {
                    X1 = simuleX,
                    Y1 = 0,
                    X2 = simuleX,
                    Y2 = height,
                    Stroke = _fircaSaatCizgisi,
                    StrokeThickness = 2.0,
                    IsHitTestVisible = false
                };
                canvas.Children.Add(simuleCizgi);
            }
        }
    }

    private FrameworkElement OlusturOgeKontrolu(TakvimOgesi oge, double genislik, double yukseklik)
    {
        var border = new Border
        {
            Width = genislik,
            Height = yukseklik,
            Background = oge.ArkaplanRengi,
            BorderBrush = oge.IsSelected ? new SolidColorBrush(Color.FromRgb(37, 99, 235)) : oge.KenarlikRengi,
            BorderThickness = oge.IsSelected ? new Thickness(2.5) : new Thickness(1.5),
            CornerRadius = new CornerRadius(5),
            Cursor = Cursors.Hand,
            ToolTip = OlusturZenginToolTip(oge)
        };

        if (oge.KenarlikDeseni != null)
        {
            // Kesikli kenarlık stili (İptal, Gelmedi, Hazırlık)
        }

        // Sol kenar renk şeridi
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var solSerit = new Border
        {
            Background = oge.VurguRengi,
            CornerRadius = new CornerRadius(3, 0, 0, 3)
        };
        Grid.SetColumn(solSerit, 0);
        grid.Children.Add(solSerit);

        // İçerik (Kompakt Metin ve İkon)
        var spIcerik = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(4, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var ikon = new PackIcon
        {
            Kind = oge.IkonTuru,
            Width = 14,
            Height = 14,
            Foreground = oge.MetinRengi,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        spIcerik.Children.Add(ikon);

        // Genişlik yeterliyse metinleri göster
        if (genislik > 55)
        {
            var spMetin = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var tbBaslik = new TextBlock
            {
                Text = oge.Baslik,
                FontWeight = FontWeights.Bold,
                FontSize = 10.5,
                Foreground = oge.MetinRengi,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = Math.Max(20, genislik - 24)
            };
            spMetin.Children.Add(tbBaslik);

            if (genislik > 110)
            {
                var tbSaat = new TextBlock
                {
                    Text = oge.AltBaslik,
                    FontSize = 9.5,
                    Foreground = oge.MetinRengi,
                    Opacity = 0.85,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = Math.Max(20, genislik - 24)
                };
                spMetin.Children.Add(tbSaat);
            }

            spIcerik.Children.Add(spMetin);
        }

        Grid.SetColumn(spIcerik, 1);
        grid.Children.Add(spIcerik);
        border.Child = grid;

        // Tıklama Olayı (Ayrıntıları Göster ve Seç)
        border.MouseDown += (s, e) =>
        {
            e.Handled = true;
            OgeSecildi(oge);
        };

        return border;
    }

    private object OlusturZenginToolTip(TakvimOgesi oge)
    {
        var sp = new StackPanel { MaxWidth = 280, Margin = new Thickness(4) };

        // Üst Başlık
        var spBaslik = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var badge = new Border
        {
            Background = oge.ArkaplanRengi,
            BorderBrush = oge.KenarlikRengi,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(4, 1, 4, 1),
            Margin = new Thickness(0, 0, 6, 0)
        };
        badge.Child = new TextBlock { Text = oge.Durum, FontWeight = FontWeights.Bold, FontSize = 10, Foreground = oge.MetinRengi };
        spBaslik.Children.Add(badge);

        var tbBaslik = new TextBlock { Text = oge.Baslik, FontWeight = FontWeights.Bold, FontSize = 12 };
        spBaslik.Children.Add(tbBaslik);
        sp.Children.Add(spBaslik);

        // Ayrıntılar
        if (oge.Tur == TakvimOgeTuru.Rezervasyon)
        {
            sp.Children.Add(new TextBlock { Text = $"• Numara: {oge.Id}", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Kullanıcı: {oge.KullaniciAd} ({oge.KullaniciId} - {oge.KullaniciRol})", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Aralık: {oge.ZamanAraligiMetni}", FontSize = 11, FontWeight = FontWeights.SemiBold });
            sp.Children.Add(new TextBlock { Text = $"• Ücret: {oge.Ucret} KP", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Paket: {(string.IsNullOrEmpty(oge.PaketId) ? "Bağımsız (Yok)" : oge.PaketId)}", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Durum: {oge.Durum}", FontSize = 11, FontWeight = FontWeights.SemiBold });
        }
        else if (oge.Tur == TakvimOgeTuru.Bakim)
        {
            sp.Children.Add(new TextBlock { Text = $"• Sistem Bakım Penceresi", FontSize = 11, FontWeight = FontWeights.Bold });
            sp.Children.Add(new TextBlock { Text = $"• Kaynak: {oge.KaynakId}", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Aralık: {oge.ZamanAraligiMetni}", FontSize = 11 });
        }
        else if (oge.Tur == TakvimOgeTuru.Hazirlik)
        {
            sp.Children.Add(new TextBlock { Text = $"• Kaynak Hazırlık / Temizlik Süresi", FontSize = 11, FontWeight = FontWeights.Bold });
            sp.Children.Add(new TextBlock { Text = $"• Aralık: {oge.ZamanAraligiMetni}", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = $"• Önceki Rezervasyon: {oge.BagliRezervasyonId}", FontSize = 11 });
        }

        return sp;
    }

    private void OgeSecildi(TakvimOgesi oge)
    {
        if (SeciliOge is null || SeciliOge.Id != oge.Id || SeciliOge.Tur != oge.Tur)
        {
            PanelBildirimiGizle();
        }

        SeciliOge = oge;
        SecimPaneliniGuncelle();
        TakvimiYenile(); // Seçim çerçevesini vurgulamak için
    }

    private void SecimPaneliniGuncelle()
    {
        // Not: Eylem bildirimi burada gizlenmez; yalnızca seçim değiştiğinde (PanelBildirimiGizle) kaybolur.
        if (SeciliOge == null)
        {
            PnlRezervasyonDetayi.Visibility = Visibility.Collapsed;
            PnlBakimDetayi.Visibility = Visibility.Collapsed;
            PnlHazirlikDetayi.Visibility = Visibility.Collapsed;
            PnlGunlukOzet.Visibility = Visibility.Visible;
            return;
        }

        PnlGunlukOzet.Visibility = Visibility.Collapsed;

        if (SeciliOge.Tur == TakvimOgeTuru.Rezervasyon)
        {
            PnlRezervasyonDetayi.Visibility = Visibility.Visible;
            PnlBakimDetayi.Visibility = Visibility.Collapsed;
            PnlHazirlikDetayi.Visibility = Visibility.Collapsed;

            TxtDetayRezervasyonNo.Text = $"Rezervasyon: {SeciliOge.Id}";
            TxtDetayDurumMetni.Text = SeciliOge.Durum;
            TxtDetayKaynak.Text = $"{Sistem?.Veri.Kaynaklar.FirstOrDefault(k => k.Id == SeciliOge.KaynakId)?.Ad ?? SeciliOge.KaynakId} ({SeciliOge.KaynakId})";
            TxtDetayKullanici.Text = $"{SeciliOge.KullaniciAd} ({SeciliOge.KullaniciId} - {SeciliOge.KullaniciRol})";
            TxtDetayKullaniciBakiye.Text = $"Bakiye: {SeciliOge.KullaniciBakiye} KP • Güvenilirlik: {SeciliOge.KullaniciGuvenilirlik}%";
            TxtDetayZaman.Text = SeciliOge.ZamanAraligiMetni;
            TxtDetayTarih.Text = $"Tarih: {SeciliOge.Baslangic:dd.MM.yyyy}";
            TxtDetayUcret.Text = $"{SeciliOge.Ucret} KP";
            TxtDetayPaket.Text = string.IsNullOrEmpty(SeciliOge.PaketId) ? "Paket: Bağımsız" : $"Paket: {SeciliOge.PaketId}";

            // Duruma göre stil
            BrdDetayDurum.Background = SeciliOge.ArkaplanRengi;
            BrdDetayDurum.BorderBrush = SeciliOge.KenarlikRengi;
            TxtDetayDurumMetni.Foreground = SeciliOge.MetinRengi;
            IcnDetayDurum.Kind = SeciliOge.IkonTuru;
            IcnDetayDurum.Foreground = SeciliOge.MetinRengi;

            // Eylem butonlarının aktifliği (İşlem kolaylığı)
            BtnDetayGirisYap.IsEnabled = SeciliOge.Durum == "ONAYLI";
            BtnDetayCikisYap.IsEnabled = SeciliOge.Durum == "KULLANIMDA";
            BtnDetayIptalEt.IsEnabled = SeciliOge.Durum == "ONAYLI";

            BtnDetayGirisYap.Visibility = SeciliOge.Durum == "ONAYLI" ? Visibility.Visible : Visibility.Collapsed;
            BtnDetayCikisYap.Visibility = SeciliOge.Durum == "KULLANIMDA" ? Visibility.Visible : Visibility.Collapsed;
            BtnDetayIptalEt.Visibility = SeciliOge.Durum == "ONAYLI" ? Visibility.Visible : Visibility.Collapsed;
        }
        else if (SeciliOge.Tur == TakvimOgeTuru.Bakim)
        {
            PnlRezervasyonDetayi.Visibility = Visibility.Collapsed;
            PnlBakimDetayi.Visibility = Visibility.Visible;
            PnlHazirlikDetayi.Visibility = Visibility.Collapsed;

            TxtBakimDetayKaynak.Text = $"Kaynak: {SeciliOge.KaynakId}";
            TxtBakimDetayZaman.Text = $"Aralık: {SeciliOge.ZamanAraligiMetni}";
        }
        else if (SeciliOge.Tur == TakvimOgeTuru.Hazirlik)
        {
            PnlRezervasyonDetayi.Visibility = Visibility.Collapsed;
            PnlBakimDetayi.Visibility = Visibility.Collapsed;
            PnlHazirlikDetayi.Visibility = Visibility.Visible;

            TxtHazirlikDetayKaynak.Text = $"Kaynak: {SeciliOge.KaynakId}";
            TxtHazirlikDetayZaman.Text = $"Aralık: {SeciliOge.ZamanAraligiMetni}";
            TxtHazirlikDetayBagli.Text = $"Bağlı Rezervasyon: {SeciliOge.BagliRezervasyonId}";
        }
    }

    private void GunlukOzetiGuncelle()
    {
        if (Sistem == null)
            return;

        var gunBaslangic = SecilenGun.Date.AddHours(8);
        var gunBitis = SecilenGun.Date.AddHours(22);

        var gunlukRezervasyonlar = Sistem.Rezervasyonlar
            .Where(r => r.Baslangic < gunBitis && r.Bitis > gunBaslangic)
            .ToList();

        var bakimSayisi = Sistem.Veri.BakimPencereleri
            .Count(b => b.Baslangic < gunBitis && b.Bitis > gunBaslangic);

        TxtOzetToplamRezervasyon.Text = gunlukRezervasyonlar.Count.ToString();
        TxtOzetOnayli.Text = gunlukRezervasyonlar.Count(r => r.Durum == "ONAYLI").ToString();
        TxtOzetKullanimda.Text = gunlukRezervasyonlar.Count(r => r.Durum == "KULLANIMDA").ToString();
        TxtOzetTamamlanan.Text = gunlukRezervasyonlar.Count(r => r.Durum == "TAMAMLANDI").ToString();
        TxtOzetIptalGelmedi.Text = gunlukRezervasyonlar.Count(r => r.Durum is "IPTAL" or "GELMEDI").ToString();
        TxtOzetBakim.Text = bakimSayisi.ToString();
    }

    // =========================================================================
    // HIZLI İŞLEM BUTONLARI VE ETKİLEŞİM
    // =========================================================================

    public void SimuleGuneGit()
    {
        if (Sistem != null)
        {
            SecilenGun = Sistem.SimuleSaat.Date;
            DpTarihSecici.SelectedDate = SecilenGun;
            TakvimiYenile();
        }
    }

    public void SecilenGunuAyarla(DateTime gun)
    {
        SecilenGun = gun.Date;
        DpTarihSecici.SelectedDate = SecilenGun;
        TakvimiYenile();
    }

    public void SeciliOgeyiAyarla(TakvimOgesi? oge)
    {
        SeciliOge = oge;
        SecimPaneliniGuncelle();
        TakvimiYenile();
    }

    private void BtnDetayGirisYap_Click(object sender, RoutedEventArgs e) => EylemCalistir(RezervasyonEylemi.Giris);

    private void BtnDetayCikisYap_Click(object sender, RoutedEventArgs e) => EylemCalistir(RezervasyonEylemi.Cikis);

    private void BtnDetayIptalEt_Click(object sender, RoutedEventArgs e) => EylemCalistir(RezervasyonEylemi.Iptal);

    private void EylemCalistir(RezervasyonEylemi eylem)
    {
        if (Sistem == null || SeciliOge == null)
            return;

        var sonuc = RezervasyonEylemleri.Calistir(Sistem, eylem, SeciliOge.Id);

        // Sonuç (iade, bakiye, güvenilirlik, OTOMATIK_ATAMA…) eylemin yapıldığı panelde kalır.
        PanelBildirimiGoster(sonuc.Mesaj, sonuc.Basarili);
        BildirimGonderildi?.Invoke(sonuc.Mesaj, sonuc.Basarili);

        if (sonuc.Basarili)
        {
            SistemGuncellendi?.Invoke();
            TakvimiYenile();
            SecimPaneliniGuncelle();
        }
    }

    private void BtnIlerle15Dk_Click(object sender, RoutedEventArgs e)
    {
        SimuleSaatiIlerlet(15);
    }

    private void BtnIlerle1Saat_Click(object sender, RoutedEventArgs e)
    {
        SimuleSaatiIlerlet(60);
    }

    private void SimuleSaatiIlerlet(int dakika)
    {
        if (Sistem == null)
            return;

        var yeniSaat = Sistem.SimuleSaat.AddMinutes(dakika);
        var zamanMetni = yeniSaat.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        using var belge = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(new { komut = "saat", zaman = zamanMetni }));
        var komut = new KomutSatiri(0, "saat", belge.RootElement.Clone());

        var sonuc = Sistem.KomutCalistir(komut);
        if (sonuc.TryGetValue("durum", out var durum) && durum?.ToString() == "TAMAM")
        {
            var mesaj = $"⏱ Simüle saat: {yeniSaat:yyyy-MM-dd HH:mm}";
            var olayMetni = RezervasyonEylemleri.OlaylariMetneCevir(sonuc);
            mesaj += string.IsNullOrWhiteSpace(olayMetni) ? " • Bu aralıkta olay oluşmadı." : $"\n{olayMetni}";
            PanelBildirimiGoster(mesaj, true);
            BildirimGonderildi?.Invoke(mesaj, true);
            SistemGuncellendi?.Invoke();
            TakvimiYenile();
        }
    }

    private void PanelBildirimiGizle()
    {
        BrdPanelBildirim.Visibility = Visibility.Collapsed;
    }

    private void PanelBildirimiGoster(string mesaj, bool basarili)
    {
        TxtPanelBildirim.Text = mesaj;
        IcnPanelBildirim.Kind = basarili ? PackIconKind.CheckCircle : PackIconKind.AlertCircle;
        IcnPanelBildirim.Foreground = basarili
            ? new SolidColorBrush(Color.FromRgb(46, 125, 50))
            : new SolidColorBrush(Color.FromRgb(198, 40, 40));

        BrdPanelBildirim.Background = basarili
            ? new SolidColorBrush(Color.FromRgb(232, 245, 233))
            : new SolidColorBrush(Color.FromRgb(255, 235, 238));

        BrdPanelBildirim.Visibility = Visibility.Visible;
    }

    public void TalepSonucunuGoster(DateTime rezervasyonGunu, string mesaj)
    {
        SecilenGun = rezervasyonGunu.Date;
        DpTarihSecici.SelectedDate = SecilenGun;
        TakvimiYenile();
        PanelBildirimiGoster(mesaj, basarili: true);
    }

    // Gezinme ve Filtreleme
    private void BtnOncekiGun_Click(object sender, RoutedEventArgs e)
    {
        SecilenGun = SecilenGun.AddDays(-1);
        DpTarihSecici.SelectedDate = SecilenGun;
        TakvimiYenile();
    }

    private void BtnSonrakiGun_Click(object sender, RoutedEventArgs e)
    {
        SecilenGun = SecilenGun.AddDays(1);
        DpTarihSecici.SelectedDate = SecilenGun;
        TakvimiYenile();
    }

    private void BtnSimuleGuneGit_Click(object sender, RoutedEventArgs e)
    {
        SimuleGuneGit();
    }

    private void DpTarihSecici_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DpTarihSecici.SelectedDate.HasValue && DpTarihSecici.SelectedDate.Value != SecilenGun)
        {
            SecilenGun = DpTarihSecici.SelectedDate.Value;
            TakvimiYenile();
        }
    }

    private void CmbKaynakTuruFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_yuklendi && !_filtreGuncelleniyor)
            TakvimiYenile();
    }

    private void TxtKaynakAra_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_yuklendi && !_filtreGuncelleniyor)
            TakvimiYenile();
    }

    private void BtnYenile_Click(object sender, RoutedEventArgs e)
    {
        TakvimiYenile();
    }

    private void BtnSecimiTemizle_Click(object sender, RoutedEventArgs e)
    {
        PanelBildirimiGizle();
        SeciliOge = null;
        SecimPaneliniGuncelle();
        TakvimiYenile();
    }

    private void CnvSaatBasliklari_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        SaatBasliklariniCiz();
    }
}
