namespace Trafera.Templates.Shared.Events.V1;

public record OrderUpdated
{
    public required string CoNum { get; init; }
    public required string CustNum { get; init; }
    public required DateTime Timestamp { get; init; }
}
