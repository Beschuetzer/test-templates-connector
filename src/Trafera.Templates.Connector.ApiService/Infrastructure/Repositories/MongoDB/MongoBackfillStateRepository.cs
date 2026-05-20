using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Templates.Connector.ApiService.Infrastructure.Models;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

internal sealed class MongoBackfillStateRepository : IBackfillStateReadRepository
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public MongoBackfillStateRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<BsonDocument>("backfill_state");
    }

    public async Task<IReadOnlyList<BackfillState>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        var sort = Builders<BsonDocument>.Sort.Ascending("entityType");
        var docs = await _collection
            .Find(FilterDefinition<BsonDocument>.Empty)
            .Sort(sort)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var results = new List<BackfillState>(docs.Count);
        foreach (var doc in docs)
        {
            results.Add(
                new BackfillState
                {
                    EntityType = doc["entityType"].AsString,
                    Edge =
                        doc.Contains("edge") && doc["edge"] is { IsBsonNull: false }
                            ? doc["edge"].ToUniversalTime()
                            : default,
                }
            );
        }

        return results;
    }
}
