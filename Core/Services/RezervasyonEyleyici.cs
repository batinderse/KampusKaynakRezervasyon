using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class RezervasyonEyleyici
{
    public static EylemSonucu Giris(
        List<RezervasyonKaydi> rezervasyonlar,
        string rezervasyonId,
        DateTime simuleSaat)
    {
        var rezervasyon = rezervasyonlar.FirstOrDefault(r => r.Id == rezervasyonId);
        if (rezervasyon is null)
        {
            return new EylemSonucu("BULUNAMADI");
        }

        if (rezervasyon.Durum != "ONAYLI")
        {
            return new EylemSonucu("DURUM_HATASI");
        }

        if (simuleSaat < rezervasyon.Baslangic.AddMinutes(-10) ||
            simuleSaat > rezervasyon.Baslangic.AddMinutes(15))
        {
            return new EylemSonucu("GIRIS_PENCERESI_DISI");
        }

        rezervasyon.Durum = "KULLANIMDA";
        return new EylemSonucu(null, YeniDurum: rezervasyon.Durum);
    }

    public static EylemSonucu Cikis(
        BaslangicVerisi veri,
        List<RezervasyonKaydi> rezervasyonlar,
        List<BeklemeKaydi> beklemeler,
        Dictionary<string, int> bakiyeler,
        Dictionary<string, int> guvenilirlikler,
        string rezervasyonId,
        DateTime simuleSaat,
        ref int sonrakiRezervasyonNo)
    {
        var rezervasyon = rezervasyonlar.FirstOrDefault(r => r.Id == rezervasyonId);
        if (rezervasyon is null)
        {
            return new EylemSonucu("BULUNAMADI");
        }

        if (rezervasyon.Durum != "KULLANIMDA")
        {
            return new EylemSonucu("DURUM_HATASI");
        }

        rezervasyon.Bitis = simuleSaat;
        rezervasyon.Durum = "TAMAMLANDI";
        var olaylar = BeklemeIsleyici.BosalanKaynaklariTara(
            veri,
            rezervasyon.KaynakId,
            simuleSaat,
            rezervasyonlar,
            beklemeler,
            bakiyeler,
            guvenilirlikler,
            ref sonrakiRezervasyonNo);

        return new EylemSonucu(
            null,
            YeniDurum: rezervasyon.Durum,
            Guvenilirlik: guvenilirlikler[rezervasyon.KullaniciId],
            Olaylar: olaylar);
    }

    public static EylemSonucu Iptal(
        BaslangicVerisi veri,
        List<RezervasyonKaydi> rezervasyonlar,
        List<BeklemeKaydi> beklemeler,
        Dictionary<string, int> bakiyeler,
        Dictionary<string, int> guvenilirlikler,
        string rezervasyonId,
        DateTime simuleSaat,
        ref int sonrakiRezervasyonNo)
    {
        var rezervasyon = rezervasyonlar.FirstOrDefault(r => r.Id == rezervasyonId);
        if (rezervasyon is null)
        {
            return new EylemSonucu("BULUNAMADI");
        }

        if (rezervasyon.Durum != "ONAYLI")
        {
            return new EylemSonucu("DURUM_HATASI");
        }

        var kalanSure = rezervasyon.Baslangic - simuleSaat;
        var iadeOrani = kalanSure >= TimeSpan.FromHours(24)
            ? 1m
            : kalanSure >= TimeSpan.FromHours(2)
                ? 0.5m
                : 0m;
        var hesaplananIade = (int)Math.Floor(rezervasyon.Ucret * iadeOrani);
        var kullanici = veri.Kullanicilar.First(k => k.Id == rezervasyon.KullaniciId);
        var haftalikKota = veri.Roller[kullanici.Rol].HaftalikKota;
        var gercekIade = Math.Min(hesaplananIade, Math.Max(0, haftalikKota - bakiyeler[kullanici.Id]));

        bakiyeler[kullanici.Id] += gercekIade;
        if (kalanSure < TimeSpan.FromHours(2))
        {
            guvenilirlikler[kullanici.Id] = Math.Max(0, guvenilirlikler[kullanici.Id] - 5);
        }

        rezervasyon.Durum = "IPTAL";
        var olaylar = BeklemeIsleyici.BosalanKaynaklariTara(
            veri,
            rezervasyon.KaynakId,
            simuleSaat,
            rezervasyonlar,
            beklemeler,
            bakiyeler,
            guvenilirlikler,
            ref sonrakiRezervasyonNo);

        return new EylemSonucu(
            null,
            YeniDurum: rezervasyon.Durum,
            Iade: gercekIade,
            Bakiye: bakiyeler[kullanici.Id],
            Guvenilirlik: guvenilirlikler[kullanici.Id],
            Olaylar: olaylar);
    }
}
