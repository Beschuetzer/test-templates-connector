namespace Trafera.Templates.Shared.Events.V1;

public record JobCreated
{
    public required string JobNumber { get; init; }
    public required int Suffix { get; init; }
    public required DateTime Timestamp { get; init; }
}
