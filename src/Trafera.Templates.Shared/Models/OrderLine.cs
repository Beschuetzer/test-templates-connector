namespace Trafera.Templates.Shared.Models;

public record OrderLine
{
    public required string CoNum { get; init; }
    public required string CoLine { get; init; }
    public string? Item { get; init; }
    public string? Description { get; init; }
    public decimal? QtyOrdered { get; init; }
    public decimal? QtyShipped { get; init; }
    public decimal? QtyInvoiced { get; init; }
    public decimal? Price { get; init; }
    public string? Status { get; init; }
    public DateTime? DueDate { get; init; }
    public string? Whse { get; init; }
    public string? MfrName { get; init; }
    public DateTime? LastModifiedDate { get; init; }
}
