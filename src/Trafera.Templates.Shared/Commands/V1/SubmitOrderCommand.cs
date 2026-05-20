namespace Trafera.Templates.Shared.Commands.V1;

public record SubmitOrderCommand
{
    public required string CustNum { get; init; }
    public required string CustPo { get; init; }
    public IReadOnlyList<SubmitOrderLineItem> Lines { get; init; } = [];
}

public record SubmitOrderLineItem
{
    public required string Item { get; init; }
    public required decimal QtyOrdered { get; init; }
    public decimal? Price { get; init; }
}
