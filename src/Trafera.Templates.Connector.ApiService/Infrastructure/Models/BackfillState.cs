namespace Trafera.Templates.Connector.ApiService.Infrastructure.Models;

/// <summary>
/// Stores the backfill progress for a specific entity type.
/// </summary>
public sealed class BackfillState
{
    /// <summary>
    /// Gets or sets the entity type associated with this backfill state.
    /// </summary>
    public required string EntityType { get; set; }

    /// <summary>
    /// Gets or sets the current backfill edge.
    /// A <see langword="null"/> value indicates that no edge has been stored yet.
    /// </summary>
    public DateTime? Edge { get; set; }
}
