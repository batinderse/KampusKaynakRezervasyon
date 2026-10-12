using System.Globalization;
using System.Text.Json;
using KampusKaynakRezervasyon.Models;
using KampusKaynakRezervasyon.Services;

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

    var komutlar = await KomutDosyasiOkuyucu.OkuAsync(komutYolu);
    var rezervasyonlar = new List<RezervasyonKaydi>();
    var beklemeler = new List<BeklemeKaydi>();
    var bakiyeler = veri.Kullanicilar.ToDictionary(k => k.Id, k => k.Bakiye);
    var guvenilirlikler = veri.Kullanicilar.ToDictionary(k => k.Id, k => k.Guvenilirlik);
    var simuleSaat = veri.Saat;
    var sonrakiRezervasyonNo = 1;
    var sonrakiPaketNo = 1;
    var sonrakiBeklemeNo = 1;
    var sonuclar = new List<Dictionary<string, object?>>();

    foreach (var komut in komutlar)
    {
        switch (komut.Tur)
        {
            case "kullanici_ekle":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var hata = VarlikEkleIsleyici.KullaniciEkle(
                    komut.Veri, veri, bakiyeler, guvenilirlikler);
                if (hata is null)
                {
                    sonuc["durum"] = "TAMAM";
                }
                else
                {
                    Red(sonuc, hata);
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "kaynak_ekle":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var hata = VarlikEkleIsleyici.KaynakEkle(komut.Veri, veri);
                if (hata is null)
                {
                    sonuc["durum"] = "TAMAM";
                }
                else
                {
                    Red(sonuc, hata);
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "rezervasyon":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var hata = TalepDogrulayici.TalebiDogrula(
                    veri, komut.Veri, rezervasyonlar, simuleSaat, guvenilirlikler);

                if (hata is not null)
                {
                    Red(sonuc, hata);
                    sonuclar.Add(sonuc);
                    break;
                }

                var kullaniciId = Metin(komut.Veri, "kullanici")!;
                var kaynakId = Metin(komut.Veri, "kaynak")!;
                var baslangic = Tarih(komut.Veri, "baslangic");
                var bitis = Tarih(komut.Veri, "bitis");
                var ucret = UcretHesaplayici.Hesapla(veri, rezervasyonlar, kaynakId, baslangic, bitis);

                if (ucret > bakiyeler[kullaniciId])
                {
                    Red(sonuc, "BAKIYE_YETERSIZ");
                }
                else
                {
                    var rezervasyonId = $"r{sonrakiRezervasyonNo++}";
                    rezervasyonlar.Add(new RezervasyonKaydi(
                        rezervasyonId, kullaniciId, kaynakId, baslangic, bitis, ucret: ucret));
                    bakiyeler[kullaniciId] -= ucret;
                    sonuc["durum"] = "TAMAM";
                    sonuc["rezervasyon_id"] = rezervasyonId;
                    sonuc["ucret"] = ucret;
                    sonuc["bakiye"] = bakiyeler[kullaniciId];
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "fiyat":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var hata = TalepDogrulayici.TalebiDogrula(
                    veri, komut.Veri, rezervasyonlar, simuleSaat, guvenilirlikler);
                if (hata is not null)
                {
                    Red(sonuc, hata);
                }
                else
                {
                    var ucret = UcretHesaplayici.Hesapla(
                        veri,
                        rezervasyonlar,
                        Metin(komut.Veri, "kaynak")!,
                        Tarih(komut.Veri, "baslangic"),
                        Tarih(komut.Veri, "bitis"));
                    sonuc["durum"] = "TAMAM";
                    sonuc["ucret"] = ucret;
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "paket":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var paket = PaketIsleyici.Isle(
                    veri,
                    komut.Veri,
                    rezervasyonlar,
                    bakiyeler,
                    sonrakiRezervasyonNo,
                    sonrakiPaketNo,
                    simuleSaat,
                    guvenilirlikler);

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
                    rezervasyonlar.AddRange(paket.OlusanRezervasyonlar);
                    var kullaniciId = Metin(komut.Veri, "kullanici")!;
                    bakiyeler[kullaniciId] = paket.KalanBakiye;
                    sonrakiRezervasyonNo = paket.SonrakiRezervasyonNo;
                    sonrakiPaketNo = paket.SonrakiPaketNo;

                    sonuc["durum"] = "TAMAM";
                    sonuc["paket_id"] = paket.PaketId;
                    sonuc["rezervasyonlar"] = paket.RezervasyonIdleri;
                    sonuc["ucretler"] = paket.Ucretler;
                    sonuc["toplam"] = paket.ToplamUcret;
                    sonuc["bakiye"] = paket.KalanBakiye;
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "bekleme":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var ekleme = BeklemeIsleyici.KayitEkle(
                    veri, komut.Veri, rezervasyonlar, simuleSaat, guvenilirlikler, sonrakiBeklemeNo);
                if (ekleme.HataKodu is not null)
                {
                    Red(sonuc, ekleme.HataKodu);
                }
                else
                {
                    var kayit = ekleme.Kayit!;
                    beklemeler.Add(kayit);
                    sonrakiBeklemeNo++;
                    sonuc["durum"] = "TAMAM";
                    sonuc["bekleme_id"] = kayit.Id;
                    sonuc["sira"] = BeklemeIsleyici.SiraBul(beklemeler, kayit, guvenilirlikler);
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "saat":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var zamanMetni = Metin(komut.Veri, "zaman");
                if (zamanMetni is null || !DateTime.TryParseExact(
                        zamanMetni,
                        "yyyy-MM-dd'T'HH:mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var yeniSaat))
                {
                    Red(sonuc, "SAAT_GERI");
                    sonuclar.Add(sonuc);
                    break;
                }

                if (yeniSaat < simuleSaat)
                {
                    Red(sonuc, "SAAT_GERI");
                    sonuclar.Add(sonuc);
                    break;
                }

                var olaylar = SaatIsleyici.Ilerle(
                    veri,
                    simuleSaat,
                    yeniSaat,
                    rezervasyonlar,
                    beklemeler,
                    bakiyeler,
                    guvenilirlikler,
                    ref sonrakiRezervasyonNo);
                simuleSaat = yeniSaat;
                sonuc["durum"] = "TAMAM";
                sonuc["olaylar"] = OlaySatirlari(olaylar);
                sonuclar.Add(sonuc);
                break;
            }

            case "giris":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var eylem = RezervasyonEyleyici.Giris(
                    rezervasyonlar, Metin(komut.Veri, "rezervasyon")!, simuleSaat);
                if (eylem.HataKodu is not null)
                {
                    Red(sonuc, eylem.HataKodu);
                }
                else
                {
                    sonuc["durum"] = "TAMAM";
                    sonuc["yeni_durum"] = eylem.YeniDurum;
                }

                sonuclar.Add(sonuc);
                break;
            }

            case "cikis":
            case "iptal":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var rezervasyonId = Metin(komut.Veri, "rezervasyon")!;
                var eylem = komut.Tur == "cikis"
                    ? RezervasyonEyleyici.Cikis(
                        veri, rezervasyonlar, beklemeler, bakiyeler, guvenilirlikler,
                        rezervasyonId, simuleSaat, ref sonrakiRezervasyonNo)
                    : RezervasyonEyleyici.Iptal(
                        veri, rezervasyonlar, beklemeler, bakiyeler, guvenilirlikler,
                        rezervasyonId, simuleSaat, ref sonrakiRezervasyonNo);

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

                sonuclar.Add(sonuc);
                break;
            }

            case "sorgu":
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                var sorguTuru = Metin(komut.Veri, "tur");
                var sorguId = Metin(komut.Veri, "id");

                if (sorguTuru == "kullanici")
                {
                    var kullanici = veri.Kullanicilar.FirstOrDefault(k => k.Id == sorguId);
                    if (kullanici is null)
                    {
                        Red(sonuc, "BULUNAMADI");
                    }
                    else
                    {
                        sonuc["durum"] = "TAMAM";
                        sonuc["bakiye"] = bakiyeler[kullanici.Id];
                        sonuc["guvenilirlik"] = guvenilirlikler[kullanici.Id];
                        sonuc["rezervasyonlar"] = rezervasyonlar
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
                    var kaynak = veri.Kaynaklar.FirstOrDefault(k => k.Id == sorguId);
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

                        foreach (var r in rezervasyonlar.Where(r =>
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

                        foreach (var b in veri.BakimPencereleri.Where(b =>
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

                sonuclar.Add(sonuc);
                break;
            }

            default:
            {
                var sonuc = YeniSonuc(komut.No, komut.Tur);
                Red(sonuc, "KOMUT_BULUNAMADI");
                sonuclar.Add(sonuc);
                break;
            }
        }
    }

    foreach (var sonuc in sonuclar)
    {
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

static Dictionary<string, object?> YeniSonuc(int no, string komut) => new()
{
    ["no"] = no,
    ["komut"] = komut,
    ["durum"] = "RED"
};

static void Red(Dictionary<string, object?> sonuc, string kod)
{
    sonuc["durum"] = "RED";
    sonuc["kod"] = kod;
}

static string? Metin(JsonElement nesne, string alan)
{
    return nesne.TryGetProperty(alan, out var deger) && deger.ValueKind == JsonValueKind.String
        ? deger.GetString()
        : null;
}

static DateTime Tarih(JsonElement nesne, string alan)
{
    return DateTime.ParseExact(
        Metin(nesne, alan)!,
        "yyyy-MM-dd'T'HH:mm",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None);
}

static string SaatMetni(DateTime zaman) => zaman.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);

static List<Dictionary<string, object?>> OlaySatirlari(IEnumerable<ZamanOlayi> olaylar)
{
    var sonuc = new List<Dictionary<string, object?>>();
    foreach (var olay in olaylar)
    {
        var satir = new Dictionary<string, object?>
        {
            ["zaman"] = SaatMetni(olay.Zaman),
            ["tur"] = olay.Tur
        };

        if (olay.Rezervasyon is not null) satir["rezervasyon"] = olay.Rezervasyon;
        if (olay.Kullanici is not null) satir["kullanici"] = olay.Kullanici;
        if (olay.Guvenilirlik is not null) satir["guvenilirlik"] = olay.Guvenilirlik;
        if (olay.Bekleme is not null) satir["bekleme"] = olay.Bekleme;
        if (olay.Ucret is not null) satir["ucret"] = olay.Ucret;
        if (olay.Bakiye is not null) satir["bakiye"] = olay.Bakiye;

        sonuc.Add(satir);
    }

    return sonuc;
}

static List<Dictionary<string, object?>> PaketKalemSonuclari(IReadOnlyList<string> kalemDurumlari)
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
