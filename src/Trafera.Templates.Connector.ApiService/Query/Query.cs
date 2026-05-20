using HotChocolate;
using Trafera.Connector.Abstractions.Health;

namespace Trafera.Templates.Connector.ApiService.Query;

public sealed partial class Query
{
    public IReadOnlyList<IngestionEntityHealth> GetIngestionHealth(
        [Service] IIngestionHealthTracker tracker
    ) => tracker.GetAllStatuses();

    public IReadOnlyList<SourceProbeHealth> GetSourceProbeHealth(
        [Service] ISourceProbeTracker tracker
    ) => tracker.GetAllStatuses();
}
