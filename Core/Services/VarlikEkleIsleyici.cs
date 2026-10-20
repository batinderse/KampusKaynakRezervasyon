using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class VarlikEkleIsleyici
{
    public static string? KullaniciEkle(
        JsonElement komut,
        BaslangicVerisi veri,
        Dictionary<string, int> bakiyeler,
        Dictionary<string, int> guvenilirlikler)
    {
        var id = Metin(komut, "id");
        if (id is not null && veri.Kullanicilar.Any(k => k.Id == id))
        {
            return "ID_MEVCUT";
        }

        var ad = Metin(komut, "ad");
        var rol = Metin(komut, "rol");
        if (id is null || ad is null || rol is null || !veri.Roller.ContainsKey(rol) ||
            !komut.TryGetProperty("sertifikalar", out var sertifikalarAlani) ||
            sertifikalarAlani.ValueKind != JsonValueKind.Array ||
            sertifikalarAlani.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String))
        {
            return "TANIMSIZ_DEGER";
        }

        if (!TamSayi(komut, "bakiye", out var bakiye) ||
            !TamSayi(komut, "guvenilirlik", out var guvenilirlik) ||
            bakiye < 0 || bakiye > veri.Roller[rol].HaftalikKota ||
            guvenilirlik is < 0 or > 100)
        {
            return "GECERSIZ_DEGER";
        }

        var kullanici = new Kullanici
        {
            Id = id,
            Ad = ad,
            Rol = rol,
            Sertifikalar = sertifikalarAlani.EnumerateArray().Select(x => x.GetString()!).ToList(),
            Bakiye = bakiye,
            Guvenilirlik = guvenilirlik
        };

        veri.Kullanicilar.Add(kullanici);
        bakiyeler.Add(id, bakiye);
        guvenilirlikler.Add(id, guvenilirlik);
        return null;
    }

    public static string? KaynakEkle(JsonElement komut, BaslangicVerisi veri)
    {
        var id = Metin(komut, "id");
        if (id is not null && veri.Kaynaklar.Any(k => k.Id == id))
        {
            return "ID_MEVCUT";
        }

        var ad = Metin(komut, "ad");
        var tur = Metin(komut, "tur");
        if (id is null || ad is null || tur is null || !veri.KaynakTurleri.ContainsKey(tur) ||
            !komut.TryGetProperty("izinli_roller", out var rollerAlani) ||
            rollerAlani.ValueKind != JsonValueKind.Array)
        {
            return "TANIMSIZ_DEGER";
        }

        var izinliRoller = rollerAlani.EnumerateArray()
            .Where(x => x.ValueKind == JsonValueKind.String)
            .Select(x => x.GetString()!)
            .ToList();
        if (izinliRoller.Count != rollerAlani.GetArrayLength() ||
            izinliRoller.Any(rol => !veri.Roller.ContainsKey(rol)))
        {
            return "TANIMSIZ_DEGER";
        }

        veri.Kaynaklar.Add(new Kaynak
        {
            Id = id,
            Ad = ad,
            Tur = tur,
            IzinliRoller = izinliRoller
        });
        return null;
    }

    private static string? Metin(JsonElement nesne, string alan)
    {
        return nesne.TryGetProperty(alan, out var deger) && deger.ValueKind == JsonValueKind.String
            ? deger.GetString()
            : null;
    }

    private static bool TamSayi(JsonElement nesne, string alan, out int sayi)
    {
        sayi = default;
        return nesne.TryGetProperty(alan, out var deger) &&
               deger.ValueKind == JsonValueKind.Number && deger.TryGetInt32(out sayi);
    }
}
