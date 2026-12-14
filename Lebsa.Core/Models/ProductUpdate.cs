namespace Lebsa.Core.Models;

/// <summary>
/// One stock edit made in the admin page: "From" is the number the admin saw, "To" the new number.
/// If a customer bought something in the meantime, "From" no longer matches and the edit is refused.
/// </summary>
public record StockEdit(int From, int To);

/// <summary>Changes the admin wants to save for one product. Anything left empty (null) stays as it is.</summary>
public record ProductUpdate(int? Price, bool? Active, Dictionary<string, StockEdit>? Stock);
