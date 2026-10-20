using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class UcretHesaplayici
{
    private static readonly int[] BantBaslangicSaatleri = [8, 10, 12, 14, 16, 18, 20];

    public static int Hesapla(
        BaslangicVerisi veri,
        IReadOnlyCollection<RezervasyonKaydi> rezervasyonlar,
        string kaynakId,
        DateTime baslangic,
        DateTime bitis)
    {
        var kaynak = veri.Kaynaklar.First(k => k.Id == kaynakId);
        var kaynakTuru = veri.KaynakTurleri[kaynak.Tur];
        var ayniTurdekiKaynakSayisi = veri.Kaynaklar.Count(k => k.Tur == kaynak.Tur);
        var bantKapasitesiDakika = ayniTurdekiKaynakSayisi * 120m;
        decimal toplam = 0;

        // Talep 15 dakikalık dilimlerden oluşur. Her dilimin ücreti,
        // o dilimin düştüğü iki saatlik bandın doluluğuna göre hesaplanır.
        for (var dilimBaslangici = baslangic; dilimBaslangici < bitis; dilimBaslangici = dilimBaslangici.AddMinutes(15))
        {
            var bantIndeksi = (dilimBaslangici.Hour - 8) / 2;
            var bantBaslangici = dilimBaslangici.Date.AddHours(BantBaslangicSaatleri[bantIndeksi]);
            var bantBitisi = bantBaslangici.AddHours(2);

            var doluDakika = rezervasyonlar
                .Where(r => r.Durum is "ONAYLI" or "KULLANIMDA")
                .Where(r => veri.Kaynaklar.Any(k => k.Id == r.KaynakId && k.Tur == kaynak.Tur))
                .Sum(r => KesisimDakikasi(r.Baslangic, r.Bitis, bantBaslangici, bantBitisi));

            var doluluk = bantKapasitesiDakika == 0
                ? 0m
                : Math.Clamp(doluDakika / bantKapasitesiDakika, 0m, 1m);
            var dolulukBasamagi = (int)Math.Floor(4m * doluluk);
            var bantCarpani = 1m + 0.25m * dolulukBasamagi;

            var pikCarpani = kaynakTuru.EnerjiYogun && dilimBaslangici.Hour is >= 10 and < 16
                ? 1.5m
                : 1m;

            var dilimUcreti = kaynakTuru.TemelUcret * 0.25m * bantCarpani * pikCarpani;
            toplam += dilimUcreti;
        }

        // Proje kuralı: küsurat tam 0,5 ise yukarı yuvarlanır.
        return (int)Math.Floor(toplam + 0.5m);
    }

    private static decimal KesisimDakikasi(DateTime baslangic1, DateTime bitis1, DateTime baslangic2, DateTime bitis2)
    {
        var kesisimBaslangici = baslangic1 > baslangic2 ? baslangic1 : baslangic2;
        var kesisimBitisi = bitis1 < bitis2 ? bitis1 : bitis2;
        return kesisimBitisi <= kesisimBaslangici
            ? 0m
            : (decimal)(kesisimBitisi - kesisimBaslangici).TotalMinutes;
    }
}
