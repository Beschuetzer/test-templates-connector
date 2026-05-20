using Trafera.Templates.Connector.ApiService.Infrastructure.Models;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

public interface IBackfillStateReadRepository
{
    Task<IReadOnlyList<BackfillState>> GetAllAsync(CancellationToken cancellationToken = default);
}
