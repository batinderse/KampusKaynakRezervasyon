namespace KampusKaynakRezervasyon.Core.Models;

public sealed record PaketIslemSonucu(
    string? HataKodu,
    string? PaketId,
    IReadOnlyList<string> KalemDurumlari,
    IReadOnlyList<string> RezervasyonIdleri,
    IReadOnlyList<int> Ucretler,
    int ToplamUcret,
    int KalanBakiye,
    IReadOnlyList<RezervasyonKaydi> OlusanRezervasyonlar,
    int SonrakiRezervasyonNo,
    int SonrakiPaketNo);
