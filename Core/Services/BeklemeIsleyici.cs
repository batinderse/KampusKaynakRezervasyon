using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class BeklemeIsleyici
{
    public static int SiraBul(
        IReadOnlyCollection<BeklemeKaydi> beklemeler,
        BeklemeKaydi aranan,
        IReadOnlyDictionary<string, int> guvenilirlikler)
    {
        var sirali = beklemeler
            .Where(b => b.KaynakId == aranan.KaynakId)
            .OrderByDescending(b => guvenilirlikler.GetValueOrDefault(b.KullaniciId))
            .ThenBy(b => b.KayitSaati)
            .ThenBy(b => IdNumarasi(b.Id))
            .ToList();
        return sirali.FindIndex(b => b.Id == aranan.Id) + 1;
    }

    public static (string? HataKodu, BeklemeKaydi? Kayit) KayitEkle(
        BaslangicVerisi veri,
        JsonElement komut,
        IReadOnlyCollection<RezervasyonKaydi> rezervasyonlar,
        DateTime simuleSaat,
        IReadOnlyDictionary<string, int> guvenilirlikler,
        int yeniId)
    {
        var hata = TalepDogrulayici.TalebiDogrula(veri, komut, rezervasyonlar, simuleSaat, guvenilirlikler);

        if (hata is null)
        {
            return ("BEKLEME_GEREKSIZ", null);
        }

        if (hata is not ("KESISME" or "HAZIRLIK_IHLALI"))
        {
            return (hata, null);
        }

        return (null, new BeklemeKaydi(
            $"b{yeniId}",
            komut.GetProperty("kullanici").GetString()!,
            komut.GetProperty("kaynak").GetString()!,
            DateTime.Parse(komut.GetProperty("baslangic").GetString()!, CultureInfo.InvariantCulture),
            DateTime.Parse(komut.GetProperty("bitis").GetString()!, CultureInfo.InvariantCulture),
            simuleSaat));
    }

    public static List<ZamanOlayi> BosalanKaynaklariTara(
        BaslangicVerisi veri,
        string kaynakId,
        DateTime simuleSaat,
        List<RezervasyonKaydi> rezervasyonlar,
        List<BeklemeKaydi> beklemeler,
        Dictionary<string, int> bakiyeler,
        Dictionary<string, int> guvenilirlikler,
        ref int sonrakiRezervasyonNo)
    {
        var olaylar = new List<ZamanOlayi>();

        // Simüle saate göre geçmişte kalmış bekleme talepleri geçersizdir.
        beklemeler.RemoveAll(b => b.Baslangic < simuleSaat);

        var siraliKayitlar = beklemeler
            .Where(b => b.KaynakId == kaynakId)
            .OrderByDescending(b => guvenilirlikler.GetValueOrDefault(b.KullaniciId))
            .ThenBy(b => b.KayitSaati)
            .ThenBy(b => IdNumarasi(b.Id))
            .ToList();

        foreach (var bekleme in siraliKayitlar)
        {
            var komut = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                kullanici = bekleme.KullaniciId,
                kaynak = bekleme.KaynakId,
                baslangic = bekleme.Baslangic.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
                bitis = bekleme.Bitis.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture)
            }));

            using (komut)
            {
                var hata = TalepDogrulayici.TalebiDogrula(
                    veri, komut.RootElement, rezervasyonlar, simuleSaat, guvenilirlikler);
                if (hata is not null)
                {
                    continue;
                }
            }

            var ucret = UcretHesaplayici.Hesapla(veri, rezervasyonlar, bekleme.KaynakId, bekleme.Baslangic, bekleme.Bitis);
            var bakiye = bakiyeler[bekleme.KullaniciId];
            if (ucret > bakiye)
            {
                continue;
            }

            var rezervasyonId = $"r{sonrakiRezervasyonNo++}";
            rezervasyonlar.Add(new RezervasyonKaydi(
                rezervasyonId,
                bekleme.KullaniciId,
                bekleme.KaynakId,
                bekleme.Baslangic,
                bekleme.Bitis,
                ucret: ucret));
            bakiyeler[bekleme.KullaniciId] -= ucret;
            beklemeler.Remove(bekleme);

            olaylar.Add(new ZamanOlayi(
                simuleSaat,
                "OTOMATIK_ATAMA",
                rezervasyonId,
                bekleme.KullaniciId,
                Bekleme: bekleme.Id,
                Ucret: ucret,
                Bakiye: bakiyeler[bekleme.KullaniciId]));
        }

        return olaylar;
    }

    public static int IdNumarasi(string id)
    {
        return int.TryParse(id.AsSpan(1), out var sayi) ? sayi : int.MaxValue;
    }
}
