namespace Trafera.Templates.Shared.Models;

public record Address
{
    public int? CustSeq { get; init; }
    public required string AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? AddressLine3 { get; init; }
    public string? AddressLine4 { get; init; }
    public required string City { get; init; }
    public required string State { get; init; }
    public required string ZipCode { get; init; }
    public string? Country { get; init; }
    public string? County { get; init; }
    public string? AddressType { get; init; }
    public string? ContactName { get; init; }
    public string? ContactPhone { get; init; }
    public string? ContactEmail { get; init; }
    public DateTime? LastModifiedDate { get; init; }
}
