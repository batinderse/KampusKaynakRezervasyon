using System.Text.Json.Serialization;

namespace KampusKaynakRezervasyon.Core.Models;

public sealed class BaslangicVerisi
{
    [JsonPropertyName("saat")]
    public DateTime Saat { get; init; }

    [JsonPropertyName("kaynak_turleri")]
    public Dictionary<string, KaynakTuru> KaynakTurleri { get; init; } = [];

    [JsonPropertyName("roller")]
    public Dictionary<string, RolKurali> Roller { get; init; } = [];

    [JsonPropertyName("kaynaklar")]
    public List<Kaynak> Kaynaklar { get; init; } = [];

    [JsonPropertyName("bakim_pencereleri")]
    public List<BakimPenceresi> BakimPencereleri { get; init; } = [];

    [JsonPropertyName("kullanicilar")]
    public List<Kullanici> Kullanicilar { get; init; } = [];
}

public sealed class KaynakTuru
{
    [JsonPropertyName("hazirlik_dk")]
    public int HazirlikDakika { get; init; }

    [JsonPropertyName("temel_ucret")]
    public int TemelUcret { get; init; }

    [JsonPropertyName("enerji_yogun")]
    public bool EnerjiYogun { get; init; }

    [JsonPropertyName("sertifika")]
    public string? Sertifika { get; init; }
}

public sealed class RolKurali
{
    [JsonPropertyName("haftalik_kota")]
    public int HaftalikKota { get; init; }

    [JsonPropertyName("ileri_gun")]
    public int IleriGun { get; init; }

    [JsonPropertyName("azami_sure_dk")]
    public int AzamiSureDakika { get; init; }
}

public sealed class Kaynak
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    [JsonPropertyName("ad")]
    public string Ad { get; init; } = "";

    [JsonPropertyName("tur")]
    public string Tur { get; init; } = "";

    [JsonPropertyName("izinli_roller")]
    public List<string> IzinliRoller { get; init; } = [];
}

public sealed class BakimPenceresi
{
    [JsonPropertyName("kaynak")]
    public string Kaynak { get; init; } = "";

    [JsonPropertyName("baslangic")]
    public DateTime Baslangic { get; init; }

    [JsonPropertyName("bitis")]
    public DateTime Bitis { get; init; }
}

public sealed class Kullanici
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    [JsonPropertyName("ad")]
    public string Ad { get; init; } = "";

    [JsonPropertyName("rol")]
    public string Rol { get; init; } = "";

    [JsonPropertyName("sertifikalar")]
    public List<string> Sertifikalar { get; init; } = [];

    [JsonPropertyName("bakiye")]
    public int Bakiye { get; init; }

    [JsonPropertyName("guvenilirlik")]
    public int Guvenilirlik { get; init; }
}
