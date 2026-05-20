namespace Trafera.Templates.Shared.Models;

public record JobMaterial
{
    public required string Job { get; init; }
    public required int Suffix { get; init; }
    public int? OperNum { get; init; }
    public int? Sequence { get; init; }
    public string? Item { get; init; }
    public string? Description { get; init; }
    public decimal? MatlQty { get; init; }
    public decimal? QtyIssued { get; init; }
    public string? UM { get; init; }
    public string? BomSeq { get; init; }
    public DateTime? LastModifiedDate { get; init; }
}
