namespace Trafera.Templates.Shared.Commands.V1;

public record UpdateCustomerCommand
{
    public required string CustNum { get; init; }
    public string? Name { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
}
