using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Connector.Abstractions.Infrastructure;
using Trafera.Connector.Abstractions.Recovery;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

internal sealed class MongoIngestionFailureRepository : IIngestionFailureRepository
{
    private readonly IMongoCollection<BsonDocument> _failures;
    private readonly IMongoCollection<BsonDocument> _deadLetters;
    private readonly IngestionRecoveryOptions _options;
    private readonly TimeProvider _timeProvider;

    public MongoIngestionFailureRepository(
        IMongoDatabase database,
        IOptions<IngestionRecoveryOptions> options,
        TimeProvider timeProvider
    )
    {
        _failures = database.GetCollection<BsonDocument>("ingestion_failures");
        _deadLetters = database.GetCollection<BsonDocument>("dead_letter");
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task RecordFailureAsync(
        string entityType,
        string entityId,
        string source,
        Exception exception,
        CancellationToken cancellationToken = default
    )
    {
        var filter =
            Builders<BsonDocument>.Filter.Eq("entityType", entityType)
            & Builders<BsonDocument>.Filter.Eq("entityId", entityId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var update = Builders<BsonDocument>
            .Update.SetOnInsert("_id", Guid.CreateVersion7().ToString())
            .Set("entityType", entityType)
            .Set("entityId", entityId)
            .Set("source", source)
            .Set("lastFailedAt", now)
            .Inc("retryCount", 1)
            .Set("lastError", exception.Message)
            .Set("lastStackTrace", exception.StackTrace)
            .SetOnInsert("firstFailedAt", now);

        var options = new FindOneAndUpdateOptions<BsonDocument>
        {
            IsUpsert = true,
            ReturnDocument = ReturnDocument.After,
        };

        var result = await _failures
            .FindOneAndUpdateAsync(filter, update, options, cancellationToken)
            .ConfigureAwait(false);

        var retryCount = result["retryCount"].AsInt32;

        // Compute and persist nextRetryAfter for server-side backoff filtering
        var backoffMinutes = _options.RetryBaseDelayMinutes * Math.Pow(2, retryCount - 1);
        var nextRetryAfter = now.AddMinutes(backoffMinutes);

        // Keep status as "Pending" until dead letter + delete succeeds.
        // Setting "Exhausted" before dead letter creates orphaned records if
        // the app crashes between the status update and the delete.
        var statusUpdate = Builders<BsonDocument>
            .Update.Set("status", "Pending")
            .Set("nextRetryAfter", nextRetryAfter);

        await _failures
            .UpdateOneAsync(filter, statusUpdate, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (retryCount >= _options.MaxRetries)
        {
            await DeadLetterAsync(filter, cancellationToken).ConfigureAwait(false);
            await _failures.DeleteOneAsync(filter, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<IngestionFailure>> GetRetryableFailuresAsync(
        int limit,
        CancellationToken cancellationToken = default
    )
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var filter =
            Builders<BsonDocument>.Filter.Eq("status", "Pending")
            & Builders<BsonDocument>.Filter.Lte("nextRetryAfter", now);
        var sort = Builders<BsonDocument>.Sort.Ascending("nextRetryAfter");

        var docs = await _failures
            .Find(filter)
            .Sort(sort)
            .Limit(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var results = new List<IngestionFailure>(docs.Count);
        foreach (var doc in docs)
        {
            results.Add(
                new IngestionFailure
                {
                    EntityType = doc["entityType"].AsString,
                    EntityId = doc["entityId"].AsString,
                    Source = doc["source"].AsString,
                    FirstFailedAt = doc["firstFailedAt"].ToUniversalTime(),
                    LastFailedAt = doc["lastFailedAt"].ToUniversalTime(),
                    RetryCount = doc["retryCount"].AsInt32,
                    Status = doc["status"].AsString,
                    LastError = doc["lastError"].AsString,
                    LastStackTrace =
                        doc.Contains("lastStackTrace")
                        && doc["lastStackTrace"] is { IsBsonNull: false }
                            ? doc["lastStackTrace"].AsString
                            : null,
                }
            );
        }

        return results;
    }

    public async Task RemoveAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default
    )
    {
        var filter =
            Builders<BsonDocument>.Filter.Eq("entityType", entityType)
            & Builders<BsonDocument>.Filter.Eq("entityId", entityId);

        await _failures.DeleteOneAsync(filter, cancellationToken).ConfigureAwait(false);
    }

    private async Task DeadLetterAsync(
        FilterDefinition<BsonDocument> filter,
        CancellationToken cancellationToken
    )
    {
        var doc = await _failures
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (doc is null)
        {
            return;
        }

        doc.Remove("_id");
        doc["_id"] = Guid.CreateVersion7().ToString();
        doc["exhaustedAt"] = _timeProvider.GetUtcNow().UtcDateTime;

        await _deadLetters
            .InsertOneAsync(doc, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}
