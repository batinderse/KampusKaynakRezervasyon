using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class PaketIsleyici
{
    public static PaketIslemSonucu Isle(
        BaslangicVerisi veri,
        JsonElement komut,
        IReadOnlyCollection<RezervasyonKaydi> rezervasyonlar,
        IReadOnlyDictionary<string, int> bakiyeler,
        int sonrakiRezervasyonNo,
        int sonrakiPaketNo,
        DateTime? simuleSaat = null,
        IReadOnlyDictionary<string, int>? guvenilirlikler = null)
    {
        var kullaniciId = MetinAl(komut, "kullanici");
        var kullanici = veri.Kullanicilar.FirstOrDefault(k => k.Id == kullaniciId);

        if (kullanici is null)
        {
            return Reddet("BULUNAMADI");
        }

        if (!komut.TryGetProperty("kalemler", out var kalemAlani) ||
            kalemAlani.ValueKind != JsonValueKind.Array)
        {
            return Reddet("PAKET_BOYUTU");
        }

        var kalemler = kalemAlani.EnumerateArray().ToList();
        if (kalemler.Count is < 2 or > 4)
        {
            return Reddet("PAKET_BOYUTU");
        }

        var guvenilirlik = guvenilirlikler?.GetValueOrDefault(kullanici.Id, kullanici.Guvenilirlik)
            ?? kullanici.Guvenilirlik;
        if (guvenilirlik < 50)
        {
            return Reddet("GUVENILIRLIK_DUSUK");
        }

        // Her kalem, paket henüz eklenmemiş gibi aynı mevcut duruma göre doğrulanır.
        var kalemHatalari = kalemler
            .Select(kalem => TalepDogrulayici.TalebiDogrula(
                veri,
                RezervasyonKomutunaCevir(kullaniciId!, kalem),
                rezervasyonlar,
                simuleSaat,
                guvenilirlikler))
            .ToList();

        if (kalemHatalari.Any(hata => hata is not null))
        {
            var durumlar = kalemHatalari
                .Select((hata, sira) => hata is null ? $"{sira}: TAMAM" : $"{sira}: RED {hata}")
                .ToList();
            return Reddet("PAKET_RED", durumlar);
        }

        // Kalemler tek tek uygun olsa bile kendi aralarında çakışabilir.
        for (var i = 0; i < kalemler.Count; i++)
        {
            for (var j = i + 1; j < kalemler.Count; j++)
            {
                if (PaketKalemleriCakisiyor(veri, kullaniciId!, kalemler[i], kalemler[j]))
                {
                    return Reddet("PAKET_ICI_KESISME", Enumerable.Range(0, kalemler.Count)
                        .Select(sira => $"{sira}: TAMAM").ToList());
                }
            }
        }

        // Ücretler, paketin eklenmesinden önceki doluluğa göre ayrı ayrı hesaplanır.
        var ucretler = kalemler.Select(kalem =>
        {
            var kaynak = MetinAl(kalem, "kaynak")!;
            var baslangic = DateTime.Parse(MetinAl(kalem, "baslangic")!, CultureInfo.InvariantCulture);
            var bitis = DateTime.Parse(MetinAl(kalem, "bitis")!, CultureInfo.InvariantCulture);
            return UcretHesaplayici.Hesapla(veri, rezervasyonlar, kaynak, baslangic, bitis);
        }).ToList();

        var toplamUcret = ucretler.Sum();
        var bakiye = bakiyeler[kullaniciId!];
        if (toplamUcret > bakiye)
        {
            return Reddet("BAKIYE_YETERSIZ", Enumerable.Range(0, kalemler.Count)
                .Select(sira => $"{sira}: TAMAM").ToList(),
                ucretler, toplamUcret, bakiye);
        }

        var paketId = $"p{sonrakiPaketNo}";
        var yeniKayitlar = new List<RezervasyonKaydi>();
        for (var i = 0; i < kalemler.Count; i++)
        {
            var kalem = kalemler[i];
            yeniKayitlar.Add(new RezervasyonKaydi(
                $"r{sonrakiRezervasyonNo + i}",
                kullaniciId!,
                MetinAl(kalem, "kaynak")!,
                DateTime.Parse(MetinAl(kalem, "baslangic")!, CultureInfo.InvariantCulture),
                DateTime.Parse(MetinAl(kalem, "bitis")!, CultureInfo.InvariantCulture),
                "ONAYLI",
                ucretler[i],
                paketId));
        }

        return new PaketIslemSonucu(
            null,
            paketId,
            Enumerable.Range(0, kalemler.Count).Select(sira => $"{sira}: TAMAM").ToList(),
            yeniKayitlar.Select(kayit => kayit.Id).ToList(),
            ucretler,
            toplamUcret,
            bakiye - toplamUcret,
            yeniKayitlar,
            sonrakiRezervasyonNo + kalemler.Count,
            sonrakiPaketNo + 1);

        PaketIslemSonucu Reddet(
            string kod,
            IReadOnlyList<string>? durumlar = null,
            IReadOnlyList<int>? fiyatlar = null,
            int toplam = 0,
            int mevcutBakiye = 0) => new(
                kod, null, durumlar ?? [], [], fiyatlar ?? [], toplam, mevcutBakiye, [],
                sonrakiRezervasyonNo, sonrakiPaketNo);
    }

    private static JsonElement RezervasyonKomutunaCevir(string kullaniciId, JsonElement kalem)
    {
        var rezervasyonKomutu = new
        {
            kullanici = kullaniciId,
            kaynak = MetinAl(kalem, "kaynak"),
            baslangic = MetinAl(kalem, "baslangic"),
            bitis = MetinAl(kalem, "bitis")
        };
        using var belge = JsonDocument.Parse(JsonSerializer.Serialize(rezervasyonKomutu));
        return belge.RootElement.Clone();
    }

    private static bool PaketKalemleriCakisiyor(
        BaslangicVerisi veri,
        string kullaniciId,
        JsonElement kalem1,
        JsonElement kalem2)
    {
        var kaynak1 = MetinAl(kalem1, "kaynak");
        if (kaynak1 != MetinAl(kalem2, "kaynak"))
        {
            return false;
        }

        var baslangic1 = DateTime.Parse(MetinAl(kalem1, "baslangic")!, CultureInfo.InvariantCulture);
        var bitis1 = DateTime.Parse(MetinAl(kalem1, "bitis")!, CultureInfo.InvariantCulture);
        var baslangic2 = DateTime.Parse(MetinAl(kalem2, "baslangic")!, CultureInfo.InvariantCulture);
        var bitis2 = DateTime.Parse(MetinAl(kalem2, "bitis")!, CultureInfo.InvariantCulture);

        if (baslangic1 < bitis2 && bitis1 > baslangic2)
        {
            return true;
        }

        var bosluk = baslangic1 >= bitis2
            ? baslangic1 - bitis2
            : baslangic2 - bitis1;
        var kaynak = veri.Kaynaklar.First(k => k.Id == kaynak1);
        var hazirlikDakika = veri.KaynakTurleri[kaynak.Tur].HazirlikDakika;
        var gerekenBosluk = Math.Max(60, hazirlikDakika);

        // Paketteki bütün kalemler aynı kullanıcıya ait olduğundan 60 dakika da gerekir.
        return bosluk < TimeSpan.FromMinutes(gerekenBosluk);
    }

    private static string? MetinAl(JsonElement nesne, string alan)
    {
        return nesne.TryGetProperty(alan, out var deger) && deger.ValueKind == JsonValueKind.String
            ? deger.GetString()
            : null;
    }
}
