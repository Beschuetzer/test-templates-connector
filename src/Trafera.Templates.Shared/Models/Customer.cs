namespace Trafera.Templates.Shared.Models;

public record Customer
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string CustNum { get; init; }
    public required string Name { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Status { get; init; }
    public DateTime? LastModifiedDate { get; init; }
    public IReadOnlyList<Address> Addresses { get; init; } = [];

    public virtual bool Equals(Customer? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return CustNum == other.CustNum
            && Name == other.Name
            && Phone == other.Phone
            && Email == other.Email
            && Status == other.Status
            && LastModifiedDate == other.LastModifiedDate
            && Addresses.SequenceEqual(other.Addresses);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CustNum);
        hash.Add(Name);
        hash.Add(Phone);
        hash.Add(Email);
        hash.Add(Status);
        hash.Add(LastModifiedDate);
        return hash.ToHashCode();
    }
}
