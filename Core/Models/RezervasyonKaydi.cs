namespace KampusKaynakRezervasyon.Core.Models;

public sealed class RezervasyonKaydi(
    string id,
    string kullaniciId,
    string kaynakId,
    DateTime baslangic,
    DateTime bitis,
    string durum = "ONAYLI",
    int ucret = 0,
    string? paketId = null)
{
    public string Id { get; } = id;
    public string KullaniciId { get; } = kullaniciId;
    public string KaynakId { get; } = kaynakId;
    public DateTime Baslangic { get; } = baslangic;
    public DateTime Bitis { get; set; } = bitis;
    public string Durum { get; set; } = durum;
    public int Ucret { get; } = ucret;
    public string? PaketId { get; } = paketId;
}
