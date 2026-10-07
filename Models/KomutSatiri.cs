using System.Text.Json;

namespace KampusKaynakRezervasyon.Models;

public sealed record KomutSatiri(int No, string Tur, JsonElement Veri);
