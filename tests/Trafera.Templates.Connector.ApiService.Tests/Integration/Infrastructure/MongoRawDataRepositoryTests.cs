using Microsoft.Extensions.Time.Testing;
using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;
using Trafera.Templates.Connector.ApiService.Tests.Integration.Fixtures;

namespace Trafera.Templates.Connector.ApiService.Tests.Integration.Infrastructure;

[Collection(MongoDbCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MongoRawDataRepositoryTests
{
    private readonly MongoDbFixture _fixture;
    private readonly FakeTimeProvider _timeProvider;

    public MongoRawDataRepositoryTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
        _timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero)
        );
    }

    private MongoRawDataRepository CreateRepository(IMongoDatabase? database = null)
    {
        var db = database ?? _fixture.CreateFreshDatabase();
        return new MongoRawDataRepository(db, _timeProvider);
    }

    private static JsonDocument CreateTestJson(string id = "TEST001") =>
        JsonDocument.Parse($$"""{"id":"{{id}}","name":"Test Entity"}""");

    #region GetHashAsync

    [Fact]
    public async Task GetHashAsync_NoDocument_ReturnsNull()
    {
        var repo = CreateRepository();

        var result = await repo.GetHashAsync("SLCustomers", "NONEXISTENT");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetHashAsync_ExistingDocument_ReturnsHash()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        using var json = CreateTestJson();

        await repo.UpsertRawAsync("SLCustomers", "C001", json, "abc123hash", "1.0");

        var result = await repo.GetHashAsync("SLCustomers", "C001");

        result.Should().Be("abc123hash");
    }

    #endregion

    #region GetHashesAsync

    [Fact]
    public async Task GetHashesAsync_BatchLookup_ReturnsMatchingHashes()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        using var json1 = CreateTestJson("C001");
        using var json2 = CreateTestJson("C002");
        await repo.UpsertRawAsync("SLCustomers", "C001", json1, "hash1", "1.0");
        await repo.UpsertRawAsync("SLCustomers", "C002", json2, "hash2", "1.0");

        var result = await repo.GetHashesAsync("SLCustomers", ["C001", "C002", "C003"]);

        result.Should().HaveCount(2);
        result["C001"].Should().Be("hash1");
        result["C002"].Should().Be("hash2");
        result.Should().NotContainKey("C003");
    }

    [Fact]
    public async Task GetHashesAsync_EmptyInput_ReturnsEmptyDictionary()
    {
        var repo = CreateRepository();

        var result = await repo.GetHashesAsync("SLCustomers", []);

        result.Should().BeEmpty();
    }

    #endregion

    #region UpsertRawAsync

    [Fact]
    public async Task UpsertRawAsync_NewDocument_CreatesWithAllFields()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        using var json = CreateTestJson();

        await repo.UpsertRawAsync("SLCustomers", "C001", json, "hash123", "2.0");

        var collection = db.GetCollection<BsonDocument>("raw_data");
        var doc = await collection.Find(FilterDefinition<BsonDocument>.Empty).FirstOrDefaultAsync();

        doc.Should().NotBeNull();
        doc["entityType"].AsString.Should().Be("SLCustomers");
        doc["entityId"].AsString.Should().Be("C001");
        doc["hash"].AsString.Should().Be("hash123");
        doc["mapperVersion"].AsString.Should().Be("2.0");
        doc["lastUpdated"].ToUniversalTime().Should().Be(_timeProvider.GetUtcNow().UtcDateTime);
        doc.Contains("data").Should().BeTrue();
    }

    [Fact]
    public async Task UpsertRawAsync_ExistingDocument_UpdatesFields()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        using var json1 = CreateTestJson("C001");
        await repo.UpsertRawAsync("SLCustomers", "C001", json1, "old_hash", "1.0");

        _timeProvider.Advance(TimeSpan.FromMinutes(5));

        using var json2 = JsonDocument.Parse("""{"id":"C001","name":"Updated"}""");
        await repo.UpsertRawAsync("SLCustomers", "C001", json2, "new_hash", "2.0");

        var hash = await repo.GetHashAsync("SLCustomers", "C001");
        hash.Should().Be("new_hash");

        var collection = db.GetCollection<BsonDocument>("raw_data");
        var count = await collection.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        count.Should().Be(1, "upsert should not duplicate");
    }

    #endregion

    #region BulkUpsertRawAsync

    [Fact]
    public async Task BulkUpsertRawAsync_MultipleItems_AllPersisted()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        var items =
            new List<(string EntityId, JsonDocument RawData, string Hash, string MapperVersion)>();
        for (var i = 1; i <= 3; i++)
        {
            items.Add(
                ($"C00{i}", JsonDocument.Parse($$"""{"id":"C00{{i}}"}"""), $"hash{i}", "1.0")
            );
        }

        await repo.BulkUpsertRawAsync("SLCustomers", items);

        var collection = db.GetCollection<BsonDocument>("raw_data");
        var count = await collection.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        count.Should().Be(3);

        var hashes = await repo.GetHashesAsync("SLCustomers", ["C001", "C002", "C003"]);
        hashes.Should().HaveCount(3);

        foreach (var item in items)
        {
            item.RawData.Dispose();
        }
    }

    [Fact]
    public async Task BulkUpsertRawAsync_EmptyList_DoesNotThrow()
    {
        var repo = CreateRepository();

        var act = () => repo.BulkUpsertRawAsync("SLCustomers", []);

        await act.Should().NotThrowAsync();
    }

    #endregion

    #region GetStaleDocumentsAsync

    [Fact]
    public async Task GetStaleDocumentsAsync_MismatchedVersion_ReturnsDocuments()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        using var json = CreateTestJson("C001");

        await repo.UpsertRawAsync("SLCustomers", "C001", json, "hash1", "1.0");

        var result = await repo.GetStaleDocumentsAsync("SLCustomers", "2.0", 10);

        result.Should().HaveCount(1);
        result[0].EntityId.Should().Be("C001");
        result[0].RawData.Should().NotBeNull();
        result[0].RawData.Dispose();
    }

    [Fact]
    public async Task GetStaleDocumentsAsync_MatchingVersion_ReturnsEmpty()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        using var json = CreateTestJson("C001");

        await repo.UpsertRawAsync("SLCustomers", "C001", json, "hash1", "2.0");

        var result = await repo.GetStaleDocumentsAsync("SLCustomers", "2.0", 10);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetStaleDocumentsAsync_RespectsBatchSize()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        for (var i = 1; i <= 5; i++)
        {
            using var json = CreateTestJson($"C00{i}");
            await repo.UpsertRawAsync("SLCustomers", $"C00{i}", json, $"hash{i}", "1.0");
        }

        var result = await repo.GetStaleDocumentsAsync("SLCustomers", "2.0", 2);

        result.Should().HaveCount(2);

        foreach (var item in result)
        {
            item.RawData.Dispose();
        }
    }

    #endregion

    #region InvalidateHashesAsync

    [Fact]
    public async Task InvalidateHashesAsync_AllEntities_ClearsAllHashes()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        using var json1 = CreateTestJson("C001");
        using var json2 = CreateTestJson("C002");
        await repo.UpsertRawAsync("SLCustomers", "C001", json1, "hash1", "1.0");
        await repo.UpsertRawAsync("SLCustomers", "C002", json2, "hash2", "1.0");

        await repo.InvalidateHashesAsync("SLCustomers");

        var hashes = await repo.GetHashesAsync("SLCustomers", ["C001", "C002"]);
        hashes.Should().BeEmpty("all hashes should be nulled out");
    }

    [Fact]
    public async Task InvalidateHashesAsync_SpecificEntities_OnlyClearsTargeted()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        using var json1 = CreateTestJson("C001");
        using var json2 = CreateTestJson("C002");
        await repo.UpsertRawAsync("SLCustomers", "C001", json1, "hash1", "1.0");
        await repo.UpsertRawAsync("SLCustomers", "C002", json2, "hash2", "1.0");

        await repo.InvalidateHashesAsync("SLCustomers", ["C001"]);

        var hash1 = await repo.GetHashAsync("SLCustomers", "C001");
        var hash2 = await repo.GetHashAsync("SLCustomers", "C002");

        hash1.Should().BeNull("targeted entity hash should be invalidated");
        hash2.Should().Be("hash2", "untargeted entity hash should remain");
    }

    #endregion

    #region Historical Edge

    [Fact]
    public async Task GetHistoricalEdgeAsync_NoState_ReturnsNull()
    {
        var repo = CreateRepository();

        var result = await repo.GetHistoricalEdgeAsync("SLCustomers");

        result.Should().BeNull();
    }

    [Fact]
    public async Task SetHistoricalEdgeAsync_ThenGet_ReturnsValue()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var edge = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await repo.SetHistoricalEdgeAsync("SLCustomers", edge);

        var result = await repo.GetHistoricalEdgeAsync("SLCustomers");

        result.Should().Be(edge);
    }

    [Fact]
    public async Task SetHistoricalEdgeAsync_Updates_ExistingEdge()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var firstEdge = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var secondEdge = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        await repo.SetHistoricalEdgeAsync("SLCustomers", firstEdge);
        await repo.SetHistoricalEdgeAsync("SLCustomers", secondEdge);

        var result = await repo.GetHistoricalEdgeAsync("SLCustomers");

        result.Should().Be(secondEdge);
    }

    #endregion

    #region GetRawAsync

    [Fact]
    public async Task GetRawAsync_NoDocument_ReturnsNull()
    {
        var repo = CreateRepository();

        var result = await repo.GetRawAsync("SLCustomers", "NONEXISTENT");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetRawAsync_ExistingDocument_ReturnsJsonDocument()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        using var json = CreateTestJson("C001");

        await repo.UpsertRawAsync("SLCustomers", "C001", json, "hash1", "1.0");

        using var result = await repo.GetRawAsync("SLCustomers", "C001");

        result.Should().NotBeNull();
        result!.RootElement.GetProperty("id").GetString().Should().Be("C001");
    }

    #endregion

    #region GetLatestUpdatedAsync

    [Fact]
    public async Task GetLatestUpdatedAsync_NoDocuments_ReturnsNull()
    {
        var repo = CreateRepository();

        var result = await repo.GetLatestUpdatedAsync("SLCustomers");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetLatestUpdatedAsync_MultipleDocuments_ReturnsLatest()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        using var json1 = CreateTestJson("C001");
        await repo.UpsertRawAsync("SLCustomers", "C001", json1, "hash1", "1.0");

        _timeProvider.Advance(TimeSpan.FromMinutes(10));
        var expectedLatest = _timeProvider.GetUtcNow().UtcDateTime;

        using var json2 = CreateTestJson("C002");
        await repo.UpsertRawAsync("SLCustomers", "C002", json2, "hash2", "1.0");

        var result = await repo.GetLatestUpdatedAsync("SLCustomers");

        result.Should().Be(expectedLatest);
    }

    #endregion
}
