using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Desktop.Models;

public enum TakvimOgeTuru
{
    Rezervasyon,
    Bakim,
    Hazirlik
}

public sealed class TakvimOgesi
{
    public string Id { get; set; } = "";
    public TakvimOgeTuru Tur { get; set; }
    public string KaynakId { get; set; } = "";
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public DateTime GorunenBaslangic { get; set; }
    public DateTime GorunenBitis { get; set; }
    public int SeritNo { get; set; }

    public string Durum { get; set; } = "";
    public string? KullaniciId { get; set; }
    public string? KullaniciAd { get; set; }
    public string? KullaniciRol { get; set; }
    public int KullaniciBakiye { get; set; }
    public int KullaniciGuvenilirlik { get; set; }
    public int Ucret { get; set; }
    public string? PaketId { get; set; }
    public string? BagliRezervasyonId { get; set; }

    public string Baslik { get; set; } = "";
    public string AltBaslik { get; set; } = "";
    public string ZamanAraligiMetni => $"{Baslangic:HH:mm} - {Bitis:HH:mm} ({(int)(Bitis - Baslangic).TotalMinutes} dk)";
    public string DetayMetni { get; set; } = "";

    public Brush ArkaplanRengi { get; set; } = Brushes.Transparent;
    public Brush KenarlikRengi { get; set; } = Brushes.Gray;
    public Brush MetinRengi { get; set; } = Brushes.Black;
    public Brush VurguRengi { get; set; } = Brushes.Blue;
    public DoubleCollection? KenarlikDeseni { get; set; }
    public PackIconKind IkonTuru { get; set; } = PackIconKind.Calendar;

    public bool IsSelected { get; set; }
    public bool CakismaVar { get; set; }

    public RezervasyonKaydi? OrijinalRezervasyon { get; set; }
    public BakimPenceresi? OrijinalBakim { get; set; }
}

public sealed class KaynakSatirModeli
{
    public Kaynak Kaynak { get; set; } = null!;
    public KaynakTuru? KaynakTuru { get; set; }
    public List<TakvimOgesi> Ogeler { get; set; } = [];
    public int SeritSayisi { get; set; } = 1;
    public double SatirYuksekligi => Math.Max(56, SeritSayisi * 44 + 10);
    public bool CakismaMevcut => SeritSayisi > 1;
}
