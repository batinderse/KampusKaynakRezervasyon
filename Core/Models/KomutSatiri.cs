using System.Text.Json;

namespace KampusKaynakRezervasyon.Core.Models;

public sealed record KomutSatiri(int No, string Tur, JsonElement Veri);
