using Trafera.Connector.Abstractions.Infrastructure;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

public interface IDeadLetterReadRepository
{
    Task<IReadOnlyList<DeadLetter>> GetAllAsync(CancellationToken cancellationToken = default);
}
