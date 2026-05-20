namespace Trafera.Templates.Shared.Models;

public record Job
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string JobNumber { get; init; }
    public required int Suffix { get; init; }
    public string? Description { get; init; }
    public string? CustNum { get; init; }
    public string? Item { get; init; }
    public string? Stat { get; init; }
    public string? Type { get; init; }
    public decimal? Qty { get; init; }
    public decimal? QtyComplete { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? LastModifiedDate { get; init; }
    public IReadOnlyList<JobMaterial> Materials { get; init; } = [];

    public virtual bool Equals(Job? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return JobNumber == other.JobNumber
            && Suffix == other.Suffix
            && Description == other.Description
            && CustNum == other.CustNum
            && Item == other.Item
            && Stat == other.Stat
            && Type == other.Type
            && Qty == other.Qty
            && QtyComplete == other.QtyComplete
            && StartDate == other.StartDate
            && LastModifiedDate == other.LastModifiedDate
            && Materials.SequenceEqual(other.Materials);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(JobNumber);
        hash.Add(Suffix);
        hash.Add(Description);
        hash.Add(CustNum);
        hash.Add(Item);
        hash.Add(Stat);
        hash.Add(Type);
        hash.Add(Qty);
        hash.Add(LastModifiedDate);
        return hash.ToHashCode();
    }
}
