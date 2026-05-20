using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Connector.Abstractions.Infrastructure;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

internal sealed class MongoRawDataRepository : IRawDataRepository
{
    private readonly IMongoCollection<BsonDocument> _collection;
    private readonly IMongoCollection<BsonDocument> _historicalStateCollection;
    private readonly TimeProvider _timeProvider;

    public MongoRawDataRepository(IMongoDatabase database, TimeProvider timeProvider)
    {
        _collection = database.GetCollection<BsonDocument>("raw_data");
        _historicalStateCollection = database.GetCollection<BsonDocument>("backfill_state");
        _timeProvider = timeProvider;
    }

    public async Task<string?> GetHashAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default
    )
    {
        var filter = BuildFilter(entityType, entityId);
        var projection = Builders<BsonDocument>.Projection.Include("hash");

        var doc = await _collection
            .Find(filter)
            .Project(projection)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        var hash = doc?.GetValue("hash", BsonNull.Value);
        return hash is { IsBsonNull: false } ? hash.AsString : null;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetHashesAsync(
        string entityType,
        IEnumerable<string> entityIds,
        CancellationToken cancellationToken = default
    )
    {
        var idList = entityIds.ToList();
        if (idList.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        var filter =
            Builders<BsonDocument>.Filter.Eq("entityType", entityType)
            & Builders<BsonDocument>.Filter.In("entityId", idList);
        var projection = Builders<BsonDocument>.Projection.Include("entityId").Include("hash");

        var docs = await _collection
            .Find(filter)
            .Project(projection)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var result = new Dictionary<string, string>(docs.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var doc in docs)
        {
            var id = doc["entityId"].AsString;
            var hash = doc.GetValue("hash", BsonNull.Value);
            if (hash is { IsBsonNull: false })
            {
                result[id] = hash.AsString;
            }
        }

        return result;
    }

    public async Task<JsonDocument?> GetRawAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default
    )
    {
        var filter = BuildFilter(entityType, entityId);
        var doc = await _collection
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (doc is null || !doc.Contains("data"))
        {
            return null;
        }

        var json = doc["data"].ToJson();
        return JsonDocument.Parse(json);
    }

    public async Task UpsertRawAsync(
        string entityType,
        string entityId,
        JsonDocument rawData,
        string hash,
        string mapperVersion,
        CancellationToken cancellationToken = default
    )
    {
        var filter = BuildFilter(entityType, entityId);
        var bsonData = BsonDocument.Parse(rawData.RootElement.GetRawText());

        var update = Builders<BsonDocument>
            .Update.SetOnInsert("_id", Guid.CreateVersion7().ToString())
            .Set("entityType", entityType)
            .Set("entityId", entityId)
            .Set("hash", hash)
            .Set("data", bsonData)
            .Set("mapperVersion", mapperVersion)
            .Set("normalizedAt", _timeProvider.GetUtcNow().UtcDateTime)
            .Set("lastUpdated", _timeProvider.GetUtcNow().UtcDateTime);

        await _collection
            .UpdateOneAsync(
                filter,
                update,
                new UpdateOptions { IsUpsert = true },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    public async Task BulkUpsertRawAsync(
        string entityType,
        IReadOnlyList<(
            string EntityId,
            JsonDocument RawData,
            string Hash,
            string MapperVersion
        )> items,
        CancellationToken cancellationToken = default
    )
    {
        if (items.Count == 0)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var models = new List<WriteModel<BsonDocument>>(items.Count);

        foreach (var (entityId, rawData, hash, mapperVersion) in items)
        {
            var filter = BuildFilter(entityType, entityId);
            var bsonData = BsonDocument.Parse(rawData.RootElement.GetRawText());

            var update = Builders<BsonDocument>
                .Update.SetOnInsert("_id", Guid.CreateVersion7().ToString())
                .Set("entityType", entityType)
                .Set("entityId", entityId)
                .Set("hash", hash)
                .Set("data", bsonData)
                .Set("mapperVersion", mapperVersion)
                .Set("normalizedAt", now)
                .Set("lastUpdated", now);

            models.Add(new UpdateOneModel<BsonDocument>(filter, update) { IsUpsert = true });
        }

        await _collection
            .BulkWriteAsync(models, new BulkWriteOptions { IsOrdered = false }, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<DateTime?> GetLatestUpdatedAsync(
        string entityType,
        CancellationToken cancellationToken = default
    )
    {
        var filter = Builders<BsonDocument>.Filter.Eq("entityType", entityType);
        var sort = Builders<BsonDocument>.Sort.Descending("lastUpdated");
        var projection = Builders<BsonDocument>.Projection.Include("lastUpdated");

        var doc = await _collection
            .Find(filter)
            .Sort(sort)
            .Project(projection)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return doc?.Contains("lastUpdated") == true ? doc["lastUpdated"].ToUniversalTime() : null;
    }

    private static FilterDefinition<BsonDocument> BuildFilter(string entityType, string entityId) =>
        Builders<BsonDocument>.Filter.Eq("entityType", entityType)
        & Builders<BsonDocument>.Filter.Eq("entityId", entityId);

    public async Task<
        IReadOnlyList<(string EntityId, JsonDocument RawData)>
    > GetStaleDocumentsAsync(
        string entityType,
        string currentMapperVersion,
        int batchSize,
        CancellationToken cancellationToken = default
    )
    {
        var filter =
            Builders<BsonDocument>.Filter.Eq("entityType", entityType)
            & Builders<BsonDocument>.Filter.Ne("mapperVersion", currentMapperVersion);

        var docs = await _collection
            .Find(filter)
            .Limit(batchSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var results = new List<(string EntityId, JsonDocument RawData)>(docs.Count);
        foreach (var doc in docs)
        {
            var entityId = doc["entityId"].AsString;
            var json = doc["data"].ToJson();
            results.Add((entityId, JsonDocument.Parse(json)));
        }

        return results;
    }

    public async Task InvalidateHashesAsync(
        string entityType,
        IEnumerable<string>? entityIds = null,
        CancellationToken cancellationToken = default
    )
    {
        FilterDefinition<BsonDocument> filter;

        if (entityIds is not null)
        {
            var idList = entityIds.ToList();
            filter =
                Builders<BsonDocument>.Filter.Eq("entityType", entityType)
                & Builders<BsonDocument>.Filter.In("entityId", idList);
        }
        else
        {
            filter = Builders<BsonDocument>.Filter.Eq("entityType", entityType);
        }

        var update = Builders<BsonDocument>.Update.Set("hash", BsonNull.Value);
        await _collection
            .UpdateManyAsync(filter, update, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<DateTime?> GetHistoricalEdgeAsync(
        string entityType,
        CancellationToken cancellationToken = default
    )
    {
        var filter = Builders<BsonDocument>.Filter.Eq("entityType", entityType);
        var doc = await _historicalStateCollection
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return doc?.Contains("edge") == true ? doc["edge"].ToUniversalTime() : null;
    }

    public async Task SetHistoricalEdgeAsync(
        string entityType,
        DateTime edge,
        CancellationToken cancellationToken = default
    )
    {
        // Normalize to UTC so the driver doesn't apply a local-time offset
        if (edge.Kind != DateTimeKind.Utc)
        {
            edge = DateTime.SpecifyKind(edge, DateTimeKind.Utc);
        }

        var filter = Builders<BsonDocument>.Filter.Eq("entityType", entityType);
        var replacement = new BsonDocument { { "entityType", entityType }, { "edge", edge } };

        await _historicalStateCollection
            .ReplaceOneAsync(
                filter,
                replacement,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken
            )
            .ConfigureAwait(false);
    }
}
