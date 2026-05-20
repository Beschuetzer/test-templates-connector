namespace Trafera.Templates.Shared.Events.V1;

public record OrderCreated
{
    public required string CoNum { get; init; }
    public required string CustNum { get; init; }
    public required DateTime Timestamp { get; init; }
}
