namespace Lebsa.Core.Services;

/// <summary>The 24 governorates of Tunisia, the only values accepted as a delivery governorate.</summary>
public static class Governorates
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "Ariana", "Béja", "Ben Arous", "Bizerte", "Gabès", "Gafsa", "Jendouba", "Kairouan",
        "Kasserine", "Kébili", "Le Kef", "Mahdia", "La Manouba", "Médenine", "Monastir", "Nabeul",
        "Sfax", "Sidi Bouzid", "Siliana", "Sousse", "Tataouine", "Tozeur", "Tunis", "Zaghouan"
    };
}
