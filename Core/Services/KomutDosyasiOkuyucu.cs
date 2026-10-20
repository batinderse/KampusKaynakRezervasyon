using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public static class KomutDosyasiOkuyucu
{
    public static async Task<List<KomutSatiri>> OkuAsync(string dosyaYolu)
    {
        if (!File.Exists(dosyaYolu))
        {
            throw new FileNotFoundException("Komut dosyası bulunamadı.", dosyaYolu);
        }

        var komutlar = new List<KomutSatiri>();
        using var okuyucu = new StreamReader(dosyaYolu);
        var satirNo = 0;

        while (await okuyucu.ReadLineAsync() is { } satir)
        {
            satirNo++;
            if (string.IsNullOrWhiteSpace(satir))
            {
                continue;
            }

            try
            {
                using var belge = JsonDocument.Parse(satir);
                var kok = belge.RootElement;

                if (!kok.TryGetProperty("komut", out var turAlani) || turAlani.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException($"{satirNo}. satırda 'komut' alanı yok veya metin değil.");
                }

                komutlar.Add(new KomutSatiri(
                    komutlar.Count + 1,
                    turAlani.GetString()!,
                    kok.Clone()));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{satirNo}. satır geçerli JSON değil: {ex.Message}", ex);
            }
        }

        return komutlar;
    }
}
