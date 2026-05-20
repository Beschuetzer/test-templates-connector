namespace Trafera.Templates.Shared.Models;

public record Order
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string CoNum { get; init; }
    public required string CustNum { get; init; }
    public DateTime? OrderDate { get; init; }
    public DateTime? DueDate { get; init; }
    public string? Status { get; init; }
    public decimal? Amount { get; init; }
    public string? CustPo { get; init; }
    public string? Type { get; init; }
    public DateTime? LastModifiedDate { get; init; }
    public Address? BillToAddress { get; init; }
    public Address? ShipToAddress { get; init; }
    public IReadOnlyList<OrderLine> Lines { get; init; } = [];

    public virtual bool Equals(Order? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return CoNum == other.CoNum
            && CustNum == other.CustNum
            && OrderDate == other.OrderDate
            && DueDate == other.DueDate
            && Status == other.Status
            && Amount == other.Amount
            && CustPo == other.CustPo
            && Type == other.Type
            && LastModifiedDate == other.LastModifiedDate
            && Equals(BillToAddress, other.BillToAddress)
            && Equals(ShipToAddress, other.ShipToAddress)
            && Lines.SequenceEqual(other.Lines);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CoNum);
        hash.Add(CustNum);
        hash.Add(OrderDate);
        hash.Add(DueDate);
        hash.Add(Status);
        hash.Add(Amount);
        hash.Add(LastModifiedDate);
        return hash.ToHashCode();
    }
}
