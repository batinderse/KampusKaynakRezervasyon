namespace KampusKaynakRezervasyon.Core.Models;

public sealed record BeklemeKaydi(
    string Id,
    string KullaniciId,
    string KaynakId,
    DateTime Baslangic,
    DateTime Bitis,
    DateTime KayitSaati);
