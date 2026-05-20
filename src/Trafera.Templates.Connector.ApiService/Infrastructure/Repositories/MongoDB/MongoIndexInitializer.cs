using MongoDB.Bson;
using MongoDB.Driver;

namespace Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

internal sealed class MongoIndexInitializer : BackgroundService
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoIndexInitializer> _logger;

    public MongoIndexInitializer(IMongoDatabase database, ILogger<MongoIndexInitializer> logger)
    {
        _database = database;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.WhenAll(
                    CreateRawDataIndexesAsync(stoppingToken),
                    CreateIngestionFailureIndexesAsync(stoppingToken),
                    CreateDeadLetterIndexesAsync(stoppingToken)
                )
                .ConfigureAwait(false);

            _logger.LogInformation("MongoDB index initialization completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize MongoDB indexes");
        }
    }

    private async Task CreateRawDataIndexesAsync(CancellationToken cancellationToken)
    {
        var collection = _database.GetCollection<BsonDocument>("raw_data");

        var entityKey = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("entityType").Ascending("entityId"),
            new CreateIndexOptions { Unique = true, Name = "ux_entityType_entityId" }
        );

        var latestUpdated = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("entityType").Descending("lastUpdated"),
            new CreateIndexOptions { Name = "ix_entityType_lastUpdated" }
        );

        var mapperVersion = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("entityType").Ascending("mapperVersion"),
            new CreateIndexOptions { Name = "ix_entityType_mapperVersion" }
        );

        var ttl = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("lastUpdated"),
            new CreateIndexOptions
            {
                Name = "ix_lastUpdated_ttl",
                ExpireAfter = TimeSpan.FromDays(3650),
            }
        );

        await collection
            .Indexes.CreateManyAsync(
                [entityKey, latestUpdated, mapperVersion, ttl],
                cancellationToken
            )
            .ConfigureAwait(false);
        _logger.LogDebug("Ensured indexes on raw_data collection");
    }

    private async Task CreateIngestionFailureIndexesAsync(CancellationToken cancellationToken)
    {
        var collection = _database.GetCollection<BsonDocument>("ingestion_failures");

        var entityKey = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("entityType").Ascending("entityId"),
            new CreateIndexOptions { Unique = true, Name = "ux_entityType_entityId" }
        );

        var retryableKey = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("status").Ascending("nextRetryAfter"),
            new CreateIndexOptions { Name = "ix_status_nextRetryAfter" }
        );

        await collection
            .Indexes.CreateManyAsync([entityKey, retryableKey], cancellationToken)
            .ConfigureAwait(false);
        _logger.LogDebug("Ensured indexes on ingestion_failures collection");
    }

    private async Task CreateDeadLetterIndexesAsync(CancellationToken cancellationToken)
    {
        var collection = _database.GetCollection<BsonDocument>("dead_letter");

        var entityKey = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("entityType").Ascending("entityId"),
            new CreateIndexOptions { Unique = true, Name = "ux_entityType_entityId" }
        );

        var exhaustedAt = new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Descending("exhaustedAt"),
            new CreateIndexOptions { Name = "ix_exhaustedAt" }
        );

        await collection
            .Indexes.CreateManyAsync([entityKey, exhaustedAt], cancellationToken)
            .ConfigureAwait(false);
        _logger.LogDebug("Ensured indexes on dead_letter collection");
    }
}
