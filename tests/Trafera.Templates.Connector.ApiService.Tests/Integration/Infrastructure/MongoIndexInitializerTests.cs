using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;
using Trafera.Templates.Connector.ApiService.Tests.Integration.Fixtures;

namespace Trafera.Templates.Connector.ApiService.Tests.Integration.Infrastructure;

[Collection(MongoDbCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MongoIndexInitializerTests
{
    private readonly MongoDbFixture _fixture;

    public MongoIndexInitializerTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    private static async Task<List<BsonDocument>> GetIndexes(
        IMongoDatabase db,
        string collectionName
    )
    {
        var collection = db.GetCollection<BsonDocument>(collectionName);
        using var cursor = await collection.Indexes.ListAsync();
        return await cursor.ToListAsync();
    }

    private static bool HasIndex(List<BsonDocument> indexes, string name) =>
        indexes.Any(idx => idx["name"].AsString == name);

    private static async Task RunInitializerAsync(IMongoDatabase db)
    {
        var initializer = new MongoIndexInitializer(db, NullLogger<MongoIndexInitializer>.Instance);
        await initializer.StartAsync(CancellationToken.None);
        // BackgroundService.StartAsync fire-and-forgets ExecuteAsync — wait for it to complete
        await Task.Delay(TimeSpan.FromSeconds(2));
        await initializer.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_CreatesRawDataIndexes()
    {
        var db = _fixture.CreateFreshDatabase();

        await RunInitializerAsync(db);

        var indexes = await GetIndexes(db, "raw_data");

        HasIndex(indexes, "ux_entityType_entityId").Should().BeTrue();
        HasIndex(indexes, "ix_entityType_lastUpdated").Should().BeTrue();
        HasIndex(indexes, "ix_entityType_mapperVersion").Should().BeTrue();
        HasIndex(indexes, "ix_lastUpdated_ttl").Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_CreatesIngestionFailureIndexes()
    {
        var db = _fixture.CreateFreshDatabase();

        await RunInitializerAsync(db);

        var indexes = await GetIndexes(db, "ingestion_failures");

        HasIndex(indexes, "ux_entityType_entityId").Should().BeTrue();
        HasIndex(indexes, "ix_status_nextRetryAfter").Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_CreatesDeadLetterIndexes()
    {
        var db = _fixture.CreateFreshDatabase();

        await RunInitializerAsync(db);

        var indexes = await GetIndexes(db, "dead_letter");

        HasIndex(indexes, "ux_entityType_entityId").Should().BeTrue();
        HasIndex(indexes, "ix_exhaustedAt").Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_Idempotent_DoesNotThrowOnRerun()
    {
        var db = _fixture.CreateFreshDatabase();

        await RunInitializerAsync(db);

        var act = async () => await RunInitializerAsync(db);

        await act.Should().NotThrowAsync();
    }
}
