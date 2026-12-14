namespace Lebsa.Core.Models;

/// <summary>Who the order is for and where it must be delivered.</summary>
public class DeliveryInfo
{
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public required string Address { get; init; }
    public required string City { get; init; }
    public required string Governorate { get; init; }
    public required string PostalCode { get; init; }

    public string FullAddress => $"{Address}, {City}, {Governorate} {PostalCode}";
}
