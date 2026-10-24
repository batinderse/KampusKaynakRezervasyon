using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Core.Models;

namespace KampusKaynakRezervasyon.Core.Services;

public sealed class RezervasyonSistemi
{
    private readonly List<RezervasyonKaydi> _rezervasyonlar = [];
    private readonly List<BeklemeKaydi> _beklemeler = [];
    private readonly Dictionary<string, int> _bakiyeler = [];
    private readonly Dictionary<string, int> _guvenilirlikler = [];
    private int _sonrakiKomutNo = 1;

    public BaslangicVerisi Veri { get; private set; } = new();
    public DateTime SimuleSaat { get; private set; }
    public IReadOnlyList<RezervasyonKaydi> Rezervasyonlar => _rezervasyonlar;
    public IReadOnlyList<BeklemeKaydi> Beklemeler => _beklemeler;
    public IReadOnlyDictionary<string, int> Bakiyeler => _bakiyeler;
    public IReadOnlyDictionary<string, int> Guvenilirlikler => _guvenilirlikler;
    public event Action<KomutSatiri, Dictionary<string, object?>>? KomutTamamlandi;

    public int SonrakiRezervasyonNo { get; set; } = 1;
    public int SonrakiPaketNo { get; set; } = 1;
    public int SonrakiBeklemeNo { get; set; } = 1;

    public void DurumuYukle(BaslangicVerisi veri)
    {
        Veri = veri;
        SimuleSaat = veri.Saat;
        _rezervasyonlar.Clear();
        _beklemeler.Clear();
        _bakiyeler.Clear();
        _guvenilirlikler.Clear();

        foreach (var k in veri.Kullanicilar)
        {
            _bakiyeler[k.Id] = k.Bakiye;
            _guvenilirlikler[k.Id] = k.Guvenilirlik;
        }

        SonrakiRezervasyonNo = 1;
        SonrakiPaketNo = 1;
        SonrakiBeklemeNo = 1;
        _sonrakiKomutNo = 1;
    }

    public Dictionary<string, object?> KomutCalistir(KomutSatiri komut)
    {
        if (komut.No <= 0)
        {
            komut = komut with { No = _sonrakiKomutNo++ };
        }
        else
        {
            _sonrakiKomutNo = Math.Max(_sonrakiKomutNo, komut.No + 1);
        }

        var sonuc = YeniSonuc(komut.No, komut.Tur);

        switch (komut.Tur)
        {
            case "kullanici_ekle":
            {
                var hata = VarlikEkleIsleyici.KullaniciEkle(
                    komut.Veri, Veri, _bakiyeler, _guvenilirlikler);
                if (hata is null)
                {
                    sonuc["durum"] = "TAMAM";
                }
                else
                {
                    Red(sonuc, hata);
                }
                break;
            }

            case "kaynak_ekle":
            {
                var hata = VarlikEkleIsleyici.KaynakEkle(komut.Veri, Veri);
                if (hata is null)
                {
                    sonuc["durum"] = "TAMAM";
                }
                else
                {
                    Red(sonuc, hata);
                }
                break;
            }

            case "rezervasyon":
            {
                var hata = TalepDogrulayici.TalebiDogrula(
                    Veri, komut.Veri, _rezervasyonlar, SimuleSaat, _guvenilirlikler);

                if (hata is not null)
                {
                    Red(sonuc, hata);
                    break;
                }

                var kullaniciId = Metin(komut.Veri, "kullanici")!;
                var kaynakId = Metin(komut.Veri, "kaynak")!;
                var baslangic = Tarih(komut.Veri, "baslangic");
                var bitis = Tarih(komut.Veri, "bitis");
                var ucret = UcretHesaplayici.Hesapla(Veri, _rezervasyonlar, kaynakId, baslangic, bitis);

                if (ucret > _bakiyeler[kullaniciId])
                {
                    Red(sonuc, "BAKIYE_YETERSIZ");
                }
                else
                {
                    var rezervasyonId = $"r{SonrakiRezervasyonNo++}";
                    _rezervasyonlar.Add(new RezervasyonKaydi(
                        rezervasyonId, kullaniciId, kaynakId, baslangic, bitis, ucret: ucret));
                    _bakiyeler[kullaniciId] -= ucret;
                    sonuc["durum"] = "TAMAM";
                    sonuc["rezervasyon_id"] = rezervasyonId;
                    sonuc["ucret"] = ucret;
                    sonuc["bakiye"] = _bakiyeler[kullaniciId];
                }
                break;
            }

            case "fiyat":
            {
                var hata = TalepDogrulayici.TalebiDogrula(
                    Veri, komut.Veri, _rezervasyonlar, SimuleSaat, _guvenilirlikler);
                if (hata is not null)
                {
                    Red(sonuc, hata);
                }
                else
                {
                    var ucret = UcretHesaplayici.Hesapla(
                        Veri,
                        _rezervasyonlar,
                        Metin(komut.Veri, "kaynak")!,
                        Tarih(komut.Veri, "baslangic"),
                        Tarih(komut.Veri, "bitis"));
                    sonuc["durum"] = "TAMAM";
                    sonuc["ucret"] = ucret;
                }
                break;
            }

            case "paket":
            {
                var paket = PaketIsleyici.Isle(
                    Veri,
                    komut.Veri,
                    _rezervasyonlar,
                    _bakiyeler,
                    SonrakiRezervasyonNo,
                    SonrakiPaketNo,
                    SimuleSaat,
                    _guvenilirlikler);

                if (paket.HataKodu is not null)
                {
                    Red(sonuc, paket.HataKodu);
                    if (paket.HataKodu is "PAKET_BOYUTU" or "GUVENILIRLIK_DUSUK")
                    {
                        sonuc["kalemler"] = Array.Empty<object>();
                    }
                    else if (paket.KalemDurumlari.Count > 0)
                    {
                        sonuc["kalemler"] = PaketKalemSonuclari(paket.KalemDurumlari);
                    }
                }
                else
                {
                    _rezervasyonlar.AddRange(paket.OlusanRezervasyonlar);
                    var kullaniciId = Metin(komut.Veri, "kullanici")!;
                    _bakiyeler[kullaniciId] = paket.KalanBakiye;
                    SonrakiRezervasyonNo = paket.SonrakiRezervasyonNo;
                    SonrakiPaketNo = paket.SonrakiPaketNo;

                    sonuc["durum"] = "TAMAM";
                    sonuc["paket_id"] = paket.PaketId;
                    sonuc["rezervasyonlar"] = paket.RezervasyonIdleri;
                    sonuc["ucretler"] = paket.Ucretler;
                    sonuc["toplam"] = paket.ToplamUcret;
                    sonuc["bakiye"] = paket.KalanBakiye;
                }
                break;
            }

            case "bekleme":
            {
                var ekleme = BeklemeIsleyici.KayitEkle(
                    Veri, komut.Veri, _rezervasyonlar, SimuleSaat, _guvenilirlikler, SonrakiBeklemeNo);
                if (ekleme.HataKodu is not null)
                {
                    Red(sonuc, ekleme.HataKodu);
                }
                else
                {
                    var kayit = ekleme.Kayit!;
                    _beklemeler.Add(kayit);
                    SonrakiBeklemeNo++;
                    sonuc["durum"] = "TAMAM";
                    sonuc["bekleme_id"] = kayit.Id;
                    sonuc["sira"] = BeklemeIsleyici.SiraBul(_beklemeler, kayit, _guvenilirlikler);
                }
                break;
            }

            case "saat":
            {
                var zamanMetni = Metin(komut.Veri, "zaman");
                if (zamanMetni is null || !DateTime.TryParseExact(
                        zamanMetni,
                        "yyyy-MM-dd'T'HH:mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var yeniSaat))
                {
                    Red(sonuc, "SAAT_GERI");
                    break;
                }

                if (yeniSaat < SimuleSaat)
                {
                    Red(sonuc, "SAAT_GERI");
                    break;
                }

                var sonrakiRezNo = SonrakiRezervasyonNo;
                var olaylar = SaatIsleyici.Ilerle(
                    Veri,
                    SimuleSaat,
                    yeniSaat,
                    _rezervasyonlar,
                    _beklemeler,
                    _bakiyeler,
                    _guvenilirlikler,
                    ref sonrakiRezNo);
                SonrakiRezervasyonNo = sonrakiRezNo;
                SimuleSaat = yeniSaat;
                sonuc["durum"] = "TAMAM";
                sonuc["olaylar"] = OlaySatirlari(olaylar);
                break;
            }

            case "giris":
            {
                var eylem = RezervasyonEyleyici.Giris(
                    _rezervasyonlar, Metin(komut.Veri, "rezervasyon")!, SimuleSaat);
                if (eylem.HataKodu is not null)
                {
                    Red(sonuc, eylem.HataKodu);
                }
                else
                {
                    sonuc["durum"] = "TAMAM";
                    sonuc["yeni_durum"] = eylem.YeniDurum;
                }
                break;
            }

            case "cikis":
            case "iptal":
            {
                var rezervasyonId = Metin(komut.Veri, "rezervasyon")!;
                var sonrakiRezNo = SonrakiRezervasyonNo;
                var eylem = komut.Tur == "cikis"
                    ? RezervasyonEyleyici.Cikis(
                        Veri, _rezervasyonlar, _beklemeler, _bakiyeler, _guvenilirlikler,
                        rezervasyonId, SimuleSaat, ref sonrakiRezNo)
                    : RezervasyonEyleyici.Iptal(
                        Veri, _rezervasyonlar, _beklemeler, _bakiyeler, _guvenilirlikler,
                        rezervasyonId, SimuleSaat, ref sonrakiRezNo);
                SonrakiRezervasyonNo = sonrakiRezNo;

                if (eylem.HataKodu is not null)
                {
                    Red(sonuc, eylem.HataKodu);
                }
                else
                {
                    sonuc["durum"] = "TAMAM";
                    if (komut.Tur == "cikis")
                    {
                        sonuc["yeni_durum"] = eylem.YeniDurum;
                        sonuc["guvenilirlik"] = eylem.Guvenilirlik;
                    }
                    else
                    {
                        sonuc["iade"] = eylem.Iade;
                        sonuc["bakiye"] = eylem.Bakiye;
                        sonuc["guvenilirlik"] = eylem.Guvenilirlik;
                    }

                    sonuc["olaylar"] = OlaySatirlari(eylem.Olaylar ?? []);
                }
                break;
            }

            case "sorgu":
            {
                var sorguTuru = Metin(komut.Veri, "tur");
                var sorguId = Metin(komut.Veri, "id");

                if (sorguTuru == "kullanici")
                {
                    var kullanici = Veri.Kullanicilar.FirstOrDefault(k => k.Id == sorguId);
                    if (kullanici is null)
                    {
                        Red(sonuc, "BULUNAMADI");
                    }
                    else
                    {
                        sonuc["durum"] = "TAMAM";
                        sonuc["bakiye"] = _bakiyeler[kullanici.Id];
                        sonuc["guvenilirlik"] = _guvenilirlikler[kullanici.Id];
                        sonuc["rezervasyonlar"] = _rezervasyonlar
                            .Where(r => r.KullaniciId == kullanici.Id)
                            .OrderBy(r => r.Baslangic)
                            .ThenBy(r => BeklemeIsleyici.IdNumarasi(r.Id))
                            .Select(r => (object)new Dictionary<string, object?>
                            {
                                ["id"] = r.Id,
                                ["kaynak"] = r.KaynakId,
                                ["baslangic"] = SaatMetni(r.Baslangic),
                                ["bitis"] = SaatMetni(r.Bitis),
                                ["durum"] = r.Durum,
                                ["ucret"] = r.Ucret
                            }).ToList();
                    }
                }
                else if (sorguTuru == "kaynak")
                {
                    var kaynak = Veri.Kaynaklar.FirstOrDefault(k => k.Id == sorguId);
                    var gunMetni = Metin(komut.Veri, "gun");
                    if (kaynak is null || gunMetni is null || !DateTime.TryParseExact(
                            gunMetni, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var gun))
                    {
                        Red(sonuc, "BULUNAMADI");
                    }
                    else
                    {
                        var gunBaslangici = gun.Date;
                        var ertesiGun = gunBaslangici.AddDays(1);
                        var doluluk = new List<Dictionary<string, object?>>();

                        foreach (var r in _rezervasyonlar.Where(r =>
                                     r.KaynakId == kaynak.Id &&
                                     r.Durum is "ONAYLI" or "KULLANIMDA" &&
                                     r.Baslangic < ertesiGun && r.Bitis > gunBaslangici))
                        {
                            doluluk.Add(new Dictionary<string, object?>
                            {
                                ["baslangic"] = SaatMetni(r.Baslangic < gunBaslangici ? gunBaslangici : r.Baslangic),
                                ["bitis"] = SaatMetni(r.Bitis > ertesiGun ? ertesiGun : r.Bitis),
                                ["tur"] = "REZERVASYON",
                                ["rezervasyon"] = r.Id
                            });
                        }

                        foreach (var b in Veri.BakimPencereleri.Where(b =>
                                     b.Kaynak == kaynak.Id && b.Baslangic < ertesiGun && b.Bitis > gunBaslangici))
                        {
                            doluluk.Add(new Dictionary<string, object?>
                            {
                                ["baslangic"] = SaatMetni(b.Baslangic < gunBaslangici ? gunBaslangici : b.Baslangic),
                                ["bitis"] = SaatMetni(b.Bitis > ertesiGun ? ertesiGun : b.Bitis),
                                ["tur"] = "BAKIM"
                            });
                        }

                        sonuc["durum"] = "TAMAM";
                        sonuc["doluluk"] = doluluk
                            .OrderBy(a => (string)a["baslangic"]!)
                            .ThenBy(a => (string)a["tur"]!)
                            .ToList();
                    }
                }
                else
                {
                    Red(sonuc, "BULUNAMADI");
                }
                break;
            }

            default:
            {
                Red(sonuc, "KOMUT_BULUNAMADI");
                break;
            }
        }

        KomutTamamlandi?.Invoke(komut, sonuc);
        return sonuc;
    }

    private static Dictionary<string, object?> YeniSonuc(int no, string komut) => new()
    {
        ["no"] = no,
        ["komut"] = komut,
        ["durum"] = "RED"
    };

    private static void Red(Dictionary<string, object?> sonuc, string kod)
    {
        sonuc["durum"] = "RED";
        sonuc["kod"] = kod;
    }

    private static string? Metin(JsonElement nesne, string alan)
    {
        return nesne.TryGetProperty(alan, out var deger) && deger.ValueKind == JsonValueKind.String
            ? deger.GetString()
            : null;
    }

    private static DateTime Tarih(JsonElement nesne, string alan)
    {
        return DateTime.ParseExact(
            Metin(nesne, alan)!,
            "yyyy-MM-dd'T'HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None);
    }

    private static string SaatMetni(DateTime zaman) => zaman.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);

    private static List<Dictionary<string, object?>> OlaySatirlari(IEnumerable<ZamanOlayi> olaylar)
    {
        var sonuc = new List<Dictionary<string, object?>>();
        foreach (var olay in olaylar)
        {
            var satir = new Dictionary<string, object?>
            {
                ["zaman"] = SaatMetni(olay.Zaman),
                ["tur"] = olay.Tur
            };

            if (olay.Bekleme is not null) satir["bekleme"] = olay.Bekleme;
            if (olay.Rezervasyon is not null) satir["rezervasyon"] = olay.Rezervasyon;
            if (olay.Kullanici is not null) satir["kullanici"] = olay.Kullanici;
            if (olay.Guvenilirlik is not null) satir["guvenilirlik"] = olay.Guvenilirlik;
            if (olay.Ucret is not null) satir["ucret"] = olay.Ucret;
            if (olay.Bakiye is not null) satir["bakiye"] = olay.Bakiye;

            sonuc.Add(satir);
        }

        return sonuc;
    }

    private static List<Dictionary<string, object?>> PaketKalemSonuclari(IReadOnlyList<string> kalemDurumlari)
    {
        return kalemDurumlari.Select(durum =>
        {
            var parcalar = durum.Split(": ", 2);
            var sira = int.Parse(parcalar[0], CultureInfo.InvariantCulture);
            var red = parcalar.Length > 1 && parcalar[1].StartsWith("RED ", StringComparison.Ordinal);
            var satir = new Dictionary<string, object?>
            {
                ["sira"] = sira,
                ["durum"] = red ? "RED" : "TAMAM"
            };
            if (red) satir["kod"] = parcalar[1][4..];
            return satir;
        }).ToList();
    }
}
