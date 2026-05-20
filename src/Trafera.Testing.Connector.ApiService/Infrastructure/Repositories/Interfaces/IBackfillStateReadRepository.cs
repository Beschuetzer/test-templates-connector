using Trafera.Testing.Connector.ApiService.Infrastructure.Models;

namespace Trafera.Testing.Connector.ApiService.Infrastructure.Repositories.Interfaces;

public interface IBackfillStateReadRepository
{
    Task<IReadOnlyList<BackfillState>> GetAllAsync(CancellationToken cancellationToken = default);
}
