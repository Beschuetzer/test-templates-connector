using HotChocolate;
using HotChocolate.Data;
using HotChocolate.Types;
using Trafera.Connector.Abstractions.Infrastructure;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

namespace Trafera.Templates.Connector.ApiService.Query;

public sealed partial class Query
{
    [UsePaging]
    [UseFiltering]
    [UseSorting]
    public async Task<IReadOnlyList<DeadLetter>> GetDeadLetters(
        [Service] IDeadLetterReadRepository repository,
        CancellationToken cancellationToken
    ) => await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
}
