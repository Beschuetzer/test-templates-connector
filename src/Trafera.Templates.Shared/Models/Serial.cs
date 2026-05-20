namespace Trafera.Templates.Shared.Models;

public record Serial
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string SerNum { get; init; }
    public string? Item { get; init; }
    public string? ItemDescription { get; init; }
    public string? Stat { get; init; }
    public string? Lot { get; init; }
    public string? Loc { get; init; }
    public string? Whse { get; init; }
    public string? RefType { get; init; }
    public string? RefNum { get; init; }
    public string? RefLine { get; init; }
    public string? RefRelease { get; init; }
    public DateTime? CreateDate { get; init; }
    public DateTime? ShipDate { get; init; }
    public DateTime? ExpDate { get; init; }
    public DateTime? ManufacturedDate { get; init; }
    public DateTime? PurgeDate { get; init; }
    public string? VendNum { get; init; }
    public string? CertNum { get; init; }
    public DateTime? LastModifiedDate { get; init; }

    public virtual bool Equals(Serial? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return SerNum == other.SerNum
            && Item == other.Item
            && ItemDescription == other.ItemDescription
            && Stat == other.Stat
            && Lot == other.Lot
            && Loc == other.Loc
            && Whse == other.Whse
            && RefType == other.RefType
            && RefNum == other.RefNum
            && RefLine == other.RefLine
            && RefRelease == other.RefRelease
            && CreateDate == other.CreateDate
            && ShipDate == other.ShipDate
            && ExpDate == other.ExpDate
            && ManufacturedDate == other.ManufacturedDate
            && PurgeDate == other.PurgeDate
            && VendNum == other.VendNum
            && CertNum == other.CertNum
            && LastModifiedDate == other.LastModifiedDate;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SerNum);
        hash.Add(Item);
        hash.Add(ItemDescription);
        hash.Add(Stat);
        hash.Add(Lot);
        hash.Add(Loc);
        hash.Add(Whse);
        hash.Add(RefType);
        hash.Add(RefNum);
        hash.Add(RefLine);
        hash.Add(RefRelease);
        hash.Add(CreateDate);
        hash.Add(ShipDate);
        hash.Add(ExpDate);
        hash.Add(ManufacturedDate);
        hash.Add(PurgeDate);
        hash.Add(VendNum);
        hash.Add(CertNum);
        hash.Add(LastModifiedDate);
        return hash.ToHashCode();
    }
}
