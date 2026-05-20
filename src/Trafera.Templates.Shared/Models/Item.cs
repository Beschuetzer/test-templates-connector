namespace Trafera.Templates.Shared.Models;

public record Item
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string ItemNumber { get; init; }
    public string? Description { get; init; }
    public string? Stat { get; init; }
    public string? ProductCode { get; init; }
    public string? UM { get; init; }
    public decimal? UnitPrice1 { get; init; }
    public string? Revision { get; init; }
    public DateTime? LastModifiedDate { get; init; }

    public virtual bool Equals(Item? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return ItemNumber == other.ItemNumber
            && Description == other.Description
            && Stat == other.Stat
            && ProductCode == other.ProductCode
            && UM == other.UM
            && UnitPrice1 == other.UnitPrice1
            && Revision == other.Revision
            && LastModifiedDate == other.LastModifiedDate;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ItemNumber);
        hash.Add(Description);
        hash.Add(Stat);
        hash.Add(ProductCode);
        hash.Add(UM);
        hash.Add(UnitPrice1);
        hash.Add(Revision);
        hash.Add(LastModifiedDate);
        return hash.ToHashCode();
    }
}
