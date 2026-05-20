using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Connector.Abstractions.Infrastructure;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

internal sealed class MongoDeadLetterRepository : IDeadLetterReadRepository
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public MongoDeadLetterRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<BsonDocument>("dead_letter");
    }

    public async Task<IReadOnlyList<DeadLetter>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        var sort = Builders<BsonDocument>.Sort.Descending("exhaustedAt");
        var docs = await _collection
            .Find(FilterDefinition<BsonDocument>.Empty)
            .Sort(sort)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var results = new List<DeadLetter>(docs.Count);
        foreach (var doc in docs)
        {
            results.Add(
                new DeadLetter
                {
                    Id = Guid.TryParse(doc["_id"].AsString, out var id) ? id : Guid.Empty,
                    EntityType = doc["entityType"].AsString,
                    EntityId = doc["entityId"].AsString,
                    Source = doc["source"].AsString,
                    FirstFailedAt = doc["firstFailedAt"].ToUniversalTime(),
                    LastFailedAt = doc["lastFailedAt"].ToUniversalTime(),
                    RetryCount = doc["retryCount"].AsInt32,
                    LastError = doc["lastError"].AsString,
                    LastStackTrace =
                        doc.Contains("lastStackTrace")
                        && doc["lastStackTrace"] is { IsBsonNull: false }
                            ? doc["lastStackTrace"].AsString
                            : null,
                    ExhaustedAt =
                        doc.Contains("exhaustedAt") && doc["exhaustedAt"] is { IsBsonNull: false }
                            ? doc["exhaustedAt"].ToUniversalTime()
                            : default,
                }
            );
        }

        return results;
    }
}
