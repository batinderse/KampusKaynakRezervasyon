namespace KampusKaynakRezervasyon.Core.Models;

public sealed record ZamanOlayi(
    DateTime Zaman,
    string Tur,
    string? Rezervasyon = null,
    string? Kullanici = null,
    int? Guvenilirlik = null,
    string? Bekleme = null,
    int? Ucret = null,
    int? Bakiye = null);
