using HotChocolate;
using HotChocolate.Data;
using HotChocolate.Types;
using Trafera.Templates.Connector.ApiService.Infrastructure.Models;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

namespace Trafera.Templates.Connector.ApiService.Query;

public sealed partial class Query
{
    [UseFiltering]
    [UseSorting]
    public async Task<IReadOnlyList<BackfillState>> GetBackfillStates(
        [Service] IBackfillStateReadRepository repository,
        CancellationToken cancellationToken
    ) => await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
}
