using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

namespace KampusKaynakRezervasyon.Desktop.Controls;

public enum RezervasyonEylemi
{
    Giris,
    Cikis,
    Iptal
}

public sealed record EylemBildirimi(bool Basarili, string Mesaj);

/// <summary>
/// Giriş / çıkış / iptal komutlarını modüle gönderir ve sonucu kullanıcıya gösterilecek
/// Türkçe bir bildirime çevirir. Takvim, kullanıcı paneli ve talep sonucu aynı kodu kullanır;
/// arayüzde iş kuralı yoktur, karar her zaman modülden gelir.
/// </summary>
public static class RezervasyonEylemleri
{
    public static EylemBildirimi Calistir(RezervasyonSistemi sistem, RezervasyonEylemi eylem, string rezervasyonId)
    {
        var tur = eylem switch
        {
            RezervasyonEylemi.Giris => "giris",
            RezervasyonEylemi.Cikis => "cikis",
            _ => "iptal"
        };
        var ad = eylem switch
        {
            RezervasyonEylemi.Giris => "Giriş",
            RezervasyonEylemi.Cikis => "Çıkış",
            _ => "İptal"
        };
        var kullaniciId = sistem.Rezervasyonlar.FirstOrDefault(r => r.Id == rezervasyonId)?.KullaniciId;

        using var belge = JsonDocument.Parse(JsonSerializer.Serialize(new { komut = tur, rezervasyon = rezervasyonId }));
        var sonuc = sistem.KomutCalistir(new KomutSatiri(0, tur, belge.RootElement.Clone()));

        if (sonuc.GetValueOrDefault("durum")?.ToString() != "TAMAM")
        {
            var kod = sonuc.GetValueOrDefault("kod")?.ToString() ?? "BILINMEYEN_HATA";
            var aciklama = HataSozlugu.Aciklama(kod, "İşlem gerçekleştirilemedi.");
            return new EylemBildirimi(false, $"{ad} başarısız ({rezervasyonId}) — {kod}: {aciklama}");
        }

        var guvenilirlik = sonuc.GetValueOrDefault("guvenilirlik");
        var mesaj = eylem switch
        {
            RezervasyonEylemi.Giris =>
                $"✓ {rezervasyonId} için giriş yapıldı • Yeni durum: {sonuc.GetValueOrDefault("yeni_durum")}",
            RezervasyonEylemi.Cikis =>
                $"✓ {rezervasyonId} için çıkış yapıldı • Yeni durum: {sonuc.GetValueOrDefault("yeni_durum")}" +
                $" • Bakiye: {(kullaniciId is null ? "—" : sistem.Bakiyeler.GetValueOrDefault(kullaniciId).ToString())} KP" +
                $" • Güvenilirlik: {guvenilirlik}",
            _ =>
                $"✓ {rezervasyonId} iptal edildi • İade: {sonuc.GetValueOrDefault("iade")} KP" +
                $" • Yeni bakiye: {sonuc.GetValueOrDefault("bakiye")} KP • Güvenilirlik: {guvenilirlik}"
        };

        var olaylar = OlaylariMetneCevir(sonuc);
        if (olaylar.Length > 0)
        {
            mesaj += "\n" + olaylar;
        }

        return new EylemBildirimi(true, mesaj);
    }

    /// <summary>Sonuçtaki "olaylar" listesini (OTOMATIK_ATAMA, GELMEDI, TAMAMLANDI, HAFTALIK_SIFIRLAMA…) satır satır metne çevirir.</summary>
    public static string OlaylariMetneCevir(Dictionary<string, object?> sonuc)
    {
        if (!sonuc.TryGetValue("olaylar", out var veri) || veri is not IEnumerable<Dictionary<string, object?>> olaylar)
        {
            return "";
        }

        return string.Join("\n", olaylar.Select(OlayMetni));
    }

    private static string OlayMetni(Dictionary<string, object?> olay)
    {
        string? Al(string alan) => olay.GetValueOrDefault(alan)?.ToString();

        var zaman = Al("zaman");
        var zamanMetni = zaman is not null && DateTime.TryParseExact(
            zaman, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var z)
            ? z.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) + " "
            : "";

        var parcalar = new List<string>();
        var bekleme = Al("bekleme");
        var rezervasyon = Al("rezervasyon");
        if (bekleme is not null && rezervasyon is not null) parcalar.Add($"{bekleme} → {rezervasyon}");
        else if (rezervasyon is not null) parcalar.Add(rezervasyon);
        else if (bekleme is not null) parcalar.Add(bekleme);

        if (Al("kullanici") is { } kullanici) parcalar.Add($"kullanıcı {kullanici}");
        if (Al("ucret") is { } ucret) parcalar.Add($"ücret {ucret} KP");
        if (Al("bakiye") is { } bakiye) parcalar.Add($"bakiye {bakiye} KP");
        if (Al("guvenilirlik") is { } guvenilirlik) parcalar.Add($"güvenilirlik {guvenilirlik}");

        var baslik = $"• {zamanMetni}{Al("tur") ?? "OLAY"}";
        return parcalar.Count == 0 ? baslik : $"{baslik}: {string.Join(" • ", parcalar)}";
    }
}
