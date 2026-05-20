namespace Trafera.Templates.Shared.Events.V1;

public record ItemCreated
{
    public required string ItemNumber { get; init; }
    public required DateTime Timestamp { get; init; }
}
