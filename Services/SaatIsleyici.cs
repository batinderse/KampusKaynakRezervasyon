using KampusKaynakRezervasyon.Models;

namespace KampusKaynakRezervasyon.Services;

public static class SaatIsleyici
{
    public static List<ZamanOlayi> Ilerle(
        BaslangicVerisi veri,
        DateTime eskiSaat,
        DateTime yeniSaat,
        List<RezervasyonKaydi> rezervasyonlar,
        List<BeklemeKaydi> beklemeler,
        Dictionary<string, int> bakiyeler,
        Dictionary<string, int> guvenilirlikler,
        ref int sonrakiRezervasyonNo)
    {
        var olaylar = new List<ZamanOlayi>();
        var olayZamanlari = new SortedSet<DateTime>();

        foreach (var rezervasyon in rezervasyonlar)
        {
            var olayZamani = rezervasyon.Durum switch
            {
                "ONAYLI" => rezervasyon.Baslangic.AddMinutes(15),
                "KULLANIMDA" => rezervasyon.Bitis,
                _ => (DateTime?)null
            };

            if (olayZamani is not null && olayZamani > eskiSaat && olayZamani <= yeniSaat)
            {
                olayZamanlari.Add(olayZamani.Value);
            }
        }

        foreach (var pazartesi in PazartesiYenilemeleri(eskiSaat, yeniSaat))
        {
            olayZamanlari.Add(pazartesi);
        }

        var islenenZamanlar = new HashSet<DateTime>();
        while (true)
        {
            var olayZamani = olayZamanlari.FirstOrDefault(z => z > eskiSaat && z <= yeniSaat && !islenenZamanlar.Contains(z));
            if (olayZamani == default)
            {
                break;
            }

            islenenZamanlar.Add(olayZamani);
            var bosalanKaynaklar = new List<string>();

            // Aynı anda önce haftalık bakiyeler yenilenir.
            if (olayZamani.DayOfWeek == DayOfWeek.Monday && olayZamani.TimeOfDay == TimeSpan.Zero)
            {
                foreach (var kullanici in veri.Kullanicilar)
                {
                    var haftalikKota = veri.Roller[kullanici.Rol].HaftalikKota;
                    bakiyeler[kullanici.Id] = haftalikKota;
                }

                olaylar.Add(new ZamanOlayi(olayZamani, "HAFTALIK_SIFIRLAMA"));
            }

            // Son kullanımı bitenler önce işlenir.
            var tamamlananlar = rezervasyonlar
                .Where(r => r.Durum == "KULLANIMDA" && r.Bitis == olayZamani)
                .OrderBy(r => BeklemeIsleyici.IdNumarasi(r.Id))
                .ToList();

            foreach (var rezervasyon in tamamlananlar)
            {
                rezervasyon.Durum = "TAMAMLANDI";
                guvenilirlikler[rezervasyon.KullaniciId] = Math.Min(100, guvenilirlikler[rezervasyon.KullaniciId] + 2);
                bosalanKaynaklar.Add(rezervasyon.KaynakId);
                olaylar.Add(new ZamanOlayi(
                    olayZamani,
                    "TAMAMLANDI",
                    rezervasyon.Id,
                    rezervasyon.KullaniciId,
                    guvenilirlikler[rezervasyon.KullaniciId]));
            }

            // Başlangıçtan 15 dakika sonrasında hâlâ ONAYLI olanlar gelmemiş sayılır.
            var gelmeyenler = rezervasyonlar
                .Where(r => r.Durum == "ONAYLI" && r.Baslangic.AddMinutes(15) == olayZamani)
                .OrderBy(r => BeklemeIsleyici.IdNumarasi(r.Id))
                .ToList();

            foreach (var rezervasyon in gelmeyenler)
            {
                rezervasyon.Durum = "GELMEDI";
                guvenilirlikler[rezervasyon.KullaniciId] = Math.Max(0, guvenilirlikler[rezervasyon.KullaniciId] - 15);
                bosalanKaynaklar.Add(rezervasyon.KaynakId);
                olaylar.Add(new ZamanOlayi(
                    olayZamani,
                    "GELMEDI",
                    rezervasyon.Id,
                    rezervasyon.KullaniciId,
                    guvenilirlikler[rezervasyon.KullaniciId]));
            }

            // Boşalan kaynaklar için bekleme listesi, olay sırasını koruyarak taranır.
            foreach (var kaynakId in bosalanKaynaklar.Distinct())
            {
                var otomatikAtamalar = BeklemeIsleyici.BosalanKaynaklariTara(
                    veri,
                    kaynakId,
                    olayZamani,
                    rezervasyonlar,
                    beklemeler,
                    bakiyeler,
                    guvenilirlikler,
                    ref sonrakiRezervasyonNo);
                olaylar.AddRange(otomatikAtamalar);

                // Saat tek adımda ileri alındığında yeni atanan rezervasyonların
                // sonraki gelmeme olaylarını da aynı saat ilerletme içinde işle.
                foreach (var atama in otomatikAtamalar)
                {
                    var yeniRezervasyon = rezervasyonlar.First(r => r.Id == atama.Rezervasyon);
                    var gelmemeZamani = yeniRezervasyon.Baslangic.AddMinutes(15);
                    if (gelmemeZamani > olayZamani && gelmemeZamani <= yeniSaat)
                    {
                        olayZamanlari.Add(gelmemeZamani);
                    }
                }
            }
        }

        return olaylar;
    }

    private static IEnumerable<DateTime> PazartesiYenilemeleri(DateTime eskiSaat, DateTime yeniSaat)
    {
        var gunlerIleri = ((int)DayOfWeek.Monday - (int)eskiSaat.DayOfWeek + 7) % 7;
        var sonrakiPazartesi = eskiSaat.Date.AddDays(gunlerIleri);
        if (sonrakiPazartesi <= eskiSaat)
        {
            sonrakiPazartesi = sonrakiPazartesi.AddDays(7);
        }

        for (var tarih = sonrakiPazartesi; tarih <= yeniSaat; tarih = tarih.AddDays(7))
        {
            yield return tarih;
        }
    }
}
