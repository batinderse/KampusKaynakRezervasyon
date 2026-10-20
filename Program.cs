using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;
using KampusKaynakRezervasyon.Core.Services;

var baslangicYolu = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(AppContext.BaseDirectory, "Data", "baslangic.json");
var komutYolu = args.Length > 1
    ? Path.GetFullPath(args[1])
    : Path.Combine(AppContext.BaseDirectory, "Data", "komutlar.jsonl");

if (!File.Exists(baslangicYolu))
{
    Console.Error.WriteLine($"Başlangıç dosyası bulunamadı: {baslangicYolu}");
    return 1;
}

try
{
    var baslangicJson = await File.ReadAllTextAsync(baslangicYolu);
    var veri = JsonSerializer.Deserialize<BaslangicVerisi>(baslangicJson);
    if (veri is null)
    {
        Console.Error.WriteLine("Başlangıç dosyası boş veya okunamadı.");
        return 1;
    }

    var sistem = new RezervasyonSistemi();
    sistem.DurumuYukle(veri);

    var komutlar = await KomutDosyasiOkuyucu.OkuAsync(komutYolu);
    foreach (var komut in komutlar)
    {
        var sonuc = sistem.KomutCalistir(komut);
        Console.WriteLine(JsonSerializer.Serialize(sonuc));
    }

    return 0;
}
catch (JsonException ex)
{
    Console.Error.WriteLine($"JSON okunamadı: {ex.Message}");
    return 1;
}
catch (IOException ex)
{
    Console.Error.WriteLine($"Dosya okunamadı: {ex.Message}");
    return 1;
}
catch (InvalidDataException ex)
{
    Console.Error.WriteLine($"Komut dosyası geçersiz: {ex.Message}");
    return 1;
}
