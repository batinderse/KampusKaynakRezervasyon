namespace KampusKaynakRezervasyon.Core.Models;

public sealed record EylemSonucu(
    string? HataKodu,
    string? YeniDurum = null,
    int? Iade = null,
    int? Bakiye = null,
    int? Guvenilirlik = null,
    IReadOnlyList<ZamanOlayi>? Olaylar = null);
