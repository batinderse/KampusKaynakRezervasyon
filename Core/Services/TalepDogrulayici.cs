using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class TalepDogrulayici
{
    private const string ZamanFormati = "yyyy-MM-dd'T'HH:mm";

    // İlk aşamada K10'daki ilk sekiz rezervasyon kontrolünü uygular.
    public static string? TalebiDogrula(
        BaslangicVerisi veri,
        JsonElement komut,
        IReadOnlyCollection<RezervasyonKaydi> rezervasyonlar,
        DateTime? simuleSaat = null,
        IReadOnlyDictionary<string, int>? guvenilirlikler = null)
    {
        var simdikiSaat = simuleSaat ?? veri.Saat;
        var kullaniciId = MetinAl(komut, "kullanici");
        var kaynakId = MetinAl(komut, "kaynak");
        var kullanici = veri.Kullanicilar.FirstOrDefault(x => x.Id == kullaniciId);
        var kaynak = veri.Kaynaklar.FirstOrDefault(x => x.Id == kaynakId);

        // K10 sıra 1: kullanıcı veya kaynak bulunamadı.
        if (kullanici is null || kaynak is null)
        {
            return "BULUNAMADI";
        }

        // K10 sıra 2: saatler istenen biçimde değil, 15 dakikalık dilimde değil
        // veya bitiş başlangıçtan sonra değil.
        if (!TarihAl(komut, "baslangic", out var baslangic) ||
            !TarihAl(komut, "bitis", out var bitis) ||
            baslangic.Minute % 15 != 0 ||
            bitis.Minute % 15 != 0 ||
            baslangic.Second != 0 ||
            bitis.Second != 0 ||
            bitis <= baslangic)
        {
            return "ZAMAN_ADIMI_HATASI";
        }

        // K10 sıra 3: geçmiş başlangıç zamanı.
        if (baslangic < simdikiSaat)
        {
            return "GECMIS_ZAMAN";
        }

        // K10 sıra 4: rezervasyon aynı gün ve 08:00-22:00 arasında kalmalı.
        if (baslangic.Date != bitis.Date ||
            baslangic.TimeOfDay < TimeSpan.FromHours(8) ||
            bitis.TimeOfDay > TimeSpan.FromHours(22))
        {
            return "CALISMA_SAATI_DISI";
        }

        if (!veri.Roller.TryGetValue(kullanici.Rol, out var rolKurali))
        {
            return "BULUNAMADI";
        }

        var sureDakika = (bitis - baslangic).TotalMinutes;

        // K10 sıra 5: en az 30 dakika, rolün izin verdiği azami süre kadar.
        if (sureDakika < 30 || sureDakika > rolKurali.AzamiSureDakika)
        {
            return "SURE_SINIRI";
        }

        // K10 sıra 6: güvenilirliği düşük kullanıcılar en fazla bir gün ileriye bakabilir.
        var guvenilirlik = guvenilirlikler?.GetValueOrDefault(kullanici.Id, kullanici.Guvenilirlik)
            ?? kullanici.Guvenilirlik;
        var ileriGun = guvenilirlik < 50 ? 1 : rolKurali.IleriGun;
        if (baslangic > simdikiSaat.AddDays(ileriGun))
        {
            return "ILERI_TARIH_SINIRI";
        }

        // K10 sıra 7: kullanıcının rolü bu kaynakta rezervasyon yapabilir mi?
        if (!kaynak.IzinliRoller.Contains(kullanici.Rol))
        {
            return "ROL_IZNI_YOK";
        }

        // K10 sıra 8: kaynak türü sertifika istiyorsa kullanıcıda bulunmalı.
        if (veri.KaynakTurleri.TryGetValue(kaynak.Tur, out var kaynakTuru) &&
            kaynakTuru.Sertifika is not null &&
            !kullanici.Sertifikalar.Contains(kaynakTuru.Sertifika))
        {
            return "SERTIFIKA_YOK";
        }

        if (kaynakTuru is null)
        {
            return "BULUNAMADI";
        }

        // K10 sıra 9: bakım pencereleriyle çakışma.
        if (veri.BakimPencereleri.Any(b =>
                b.Kaynak == kaynak.Id && AraliklarKesisiyor(baslangic, bitis, b.Baslangic, b.Bitis)))
        {
            return "BAKIM";
        }

        var etkilesenDurumlar = new[] { "ONAYLI", "KULLANIMDA", "TAMAMLANDI" };
        var kaynakRezervasyonlari = rezervasyonlar
            .Where(r => r.KaynakId == kaynak.Id && etkilesenDurumlar.Contains(r.Durum))
            .ToList();

        // K10 sıra 10: onaylı veya kullanımda olan rezervasyonla çakışma.
        if (kaynakRezervasyonlari.Any(r =>
                (r.Durum is "ONAYLI" or "KULLANIMDA") &&
                AraliklarKesisiyor(baslangic, bitis, r.Baslangic, r.Bitis)))
        {
            return "KESISME";
        }

        // K10 sıra 11: kaynak türünün gerektirdiği hazırlık boşluğu.
        if (kaynakTuru.HazirlikDakika > 0 && kaynakRezervasyonlari.Any(r =>
                HazirlikIhlaliVar(baslangic, bitis, r.Baslangic, r.Bitis, kaynakTuru.HazirlikDakika)))
        {
            return "HAZIRLIK_IHLALI";
        }

        // K10 sıra 12: aynı kullanıcının aynı kaynağı arasında en az 60 dakika olmalı.
        if (rezervasyonlar.Any(r =>
                r.KullaniciId == kullanici.Id && r.KaynakId == kaynak.Id &&
                etkilesenDurumlar.Contains(r.Durum) &&
                !AraliklarKesisiyor(baslangic, bitis, r.Baslangic, r.Bitis) &&
                AralikAraligiDakika(baslangic, bitis, r.Baslangic, r.Bitis) < 60))
        {
            return "ARDISIK_KULLANIM";
        }

        return null;
    }

    private static bool AraliklarKesisiyor(DateTime baslangic1, DateTime bitis1, DateTime baslangic2, DateTime bitis2)
    {
        // Başlangıç dahil, bitiş hariç aralıklar.
        return baslangic1 < bitis2 && bitis1 > baslangic2;
    }

    private static bool HazirlikIhlaliVar(
        DateTime baslangic1,
        DateTime bitis1,
        DateTime baslangic2,
        DateTime bitis2,
        int hazirlikDakika)
    {
        var hazirlik = TimeSpan.FromMinutes(hazirlikDakika);
        if (baslangic1 >= bitis2)
        {
            return baslangic1 - bitis2 < hazirlik;
        }

        return baslangic2 - bitis1 < hazirlik;
    }

    private static double AralikAraligiDakika(DateTime baslangic1, DateTime bitis1, DateTime baslangic2, DateTime bitis2)
    {
        var aralik = baslangic1 >= bitis2
            ? baslangic1 - bitis2
            : baslangic2 - bitis1;
        return aralik.TotalMinutes;
    }

    private static string? MetinAl(JsonElement nesne, string alan)
    {
        return nesne.TryGetProperty(alan, out var deger) && deger.ValueKind == JsonValueKind.String
            ? deger.GetString()
            : null;
    }

    private static bool TarihAl(JsonElement nesne, string alan, out DateTime tarih)
    {
        tarih = default;
        var metin = MetinAl(nesne, alan);
        return metin is not null && DateTime.TryParseExact(
            metin,
            ZamanFormati,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out tarih);
    }
}
