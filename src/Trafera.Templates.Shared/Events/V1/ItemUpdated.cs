namespace Trafera.Templates.Shared.Events.V1;

public record ItemUpdated
{
    public required string ItemNumber { get; init; }
    public required DateTime Timestamp { get; init; }
}
