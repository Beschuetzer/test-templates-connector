namespace Trafera.Templates.Shared.Events.V1;

public record SerialCreated
{
    public required string SerNum { get; init; }
    public required DateTime Timestamp { get; init; }
}
