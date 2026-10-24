using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Controls;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public partial class OlayGunluguControl : UserControl
{
    private readonly ObservableCollection<OlaySatiri> _olaylar = [];
    private RezervasyonSistemi? _sistem;
    private int _sonrakiSira = 1;
    private static readonly JsonSerializerOptions JsonSecenekleri = new() { WriteIndented = true };

    public OlayGunluguControl()
    {
        InitializeComponent();
        GridOlaylar.ItemsSource = _olaylar;
    }

    public void Bagla(RezervasyonSistemi sistem)
    {
        if (_sistem is not null) _sistem.KomutTamamlandi -= KomutTamamlandi;
        _sistem = sistem;
        _sistem.KomutTamamlandi += KomutTamamlandi;
    }

    /// <summary>Yeni başlangıç dosyası yüklendiğinde önceki oturumun kayıtlarını siler.</summary>
    public void Temizle()
    {
        _olaylar.Clear();
        _sonrakiSira = 1;
        TxtSeciliKomut.Text = "";
        TxtSeciliSonuc.Text = "";
    }

    private void KomutTamamlandi(KomutSatiri komut, Dictionary<string, object?> sonuc)
    {
        var komutAlanlari = komut.Veri.EnumerateObject()
            .ToDictionary(alan => alan.Name, alan => alan.Value.Clone(), StringComparer.Ordinal);
        komutAlanlari["komut"] = JsonSerializer.SerializeToElement(komut.Tur);
        var komutJson = JsonSerializer.Serialize(komutAlanlari, JsonSecenekleri);
        var sonucJson = JsonSerializer.Serialize(sonuc, JsonSecenekleri);
        var durum = sonuc.GetValueOrDefault("durum")?.ToString() ?? "?";
        var ozet = komut.Tur == "fiyat" && sonuc.TryGetValue("ucret", out var ucret)
            ? $"Önizleme ücreti: {ucret} KP"
            : sonuc.GetValueOrDefault("kod")?.ToString()
            ?? sonuc.GetValueOrDefault("rezervasyon_id")?.ToString()
            ?? sonuc.GetValueOrDefault("paket_id")?.ToString()
            ?? sonuc.GetValueOrDefault("bekleme_id")?.ToString()
            ?? (sonuc.TryGetValue("olaylar", out var olaylar) ? $"{Count(olaylar)} olay" : "İşlem tamamlandı");

        var zaman = _sistem?.SimuleSaat ?? DateTime.MinValue;
        var komutEtiketi = komut.Tur == "fiyat" ? "fiyat • önizleme" : komut.Tur;
        _olaylar.Add(new OlaySatiri(_sonrakiSira++, zaman.ToString("yyyy-MM-dd HH:mm:ss"), komutEtiketi, durum, ozet, komutJson, sonucJson));
        GridOlaylar.SelectedItem = _olaylar[^1];
        GridOlaylar.ScrollIntoView(_olaylar[^1]);
    }

    private static int Count(object? value) => value is System.Collections.ICollection collection ? collection.Count : 0;

    private void GridOlaylar_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridOlaylar.SelectedItem is OlaySatiri satir)
        {
            TxtSeciliKomut.Text = satir.KomutJson;
            TxtSeciliSonuc.Text = satir.SonucJson;
        }
    }

    private sealed record OlaySatiri(int Sira, string Zaman, string Komut, string Durum, string Ozet, string KomutJson, string SonucJson);
}
