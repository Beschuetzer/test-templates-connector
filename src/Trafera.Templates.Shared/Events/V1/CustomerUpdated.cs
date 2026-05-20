namespace Trafera.Templates.Shared.Events.V1;

public record CustomerUpdated
{
    public required string CustNum { get; init; }
    public required string Name { get; init; }
    public required DateTime Timestamp { get; init; }
}
