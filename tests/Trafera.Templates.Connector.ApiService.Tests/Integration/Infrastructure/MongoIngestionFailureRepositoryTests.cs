using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MongoDB.Bson;
using MongoDB.Driver;
using Trafera.Connector.Abstractions.Recovery;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;
using Trafera.Templates.Connector.ApiService.Tests.Integration.Fixtures;

namespace Trafera.Templates.Connector.ApiService.Tests.Integration.Infrastructure;

[Collection(MongoDbCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MongoIngestionFailureRepositoryTests
{
    private readonly MongoDbFixture _fixture;
    private readonly FakeTimeProvider _timeProvider;

    public MongoIngestionFailureRepositoryTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
        _timeProvider = new FakeTimeProvider(
            new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero)
        );
    }

    private MongoIngestionFailureRepository CreateRepository(
        IMongoDatabase? database = null,
        IngestionRecoveryOptions? options = null
    )
    {
        var db = database ?? _fixture.CreateFreshDatabase();
        var opts = Microsoft.Extensions.Options.Options.Create(
            options ?? new IngestionRecoveryOptions()
        );
        return new MongoIngestionFailureRepository(db, opts, _timeProvider);
    }

    private static IMongoCollection<BsonDocument> GetFailuresCollection(IMongoDatabase db) =>
        db.GetCollection<BsonDocument>("ingestion_failures");

    private static IMongoCollection<BsonDocument> GetDeadLetterCollection(IMongoDatabase db) =>
        db.GetCollection<BsonDocument>("dead_letter");

    #region RecordFailureAsync

    [Fact]
    public async Task RecordFailureAsync_NewFailure_CreatesDocument()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Templates unavailable");

        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);

        var doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();

        doc.Should().NotBeNull();
        doc["entityType"].AsString.Should().Be("SLCustomers");
        doc["entityId"].AsString.Should().Be("C001");
        doc["source"].AsString.Should().Be("Live");
        doc["retryCount"].AsInt32.Should().Be(1);
        doc["status"].AsString.Should().Be("Pending");
        doc["lastError"].AsString.Should().Be("Templates unavailable");
        doc["firstFailedAt"].ToUniversalTime().Should().Be(_timeProvider.GetUtcNow().UtcDateTime);
        doc["lastFailedAt"].ToUniversalTime().Should().Be(_timeProvider.GetUtcNow().UtcDateTime);
    }

    [Fact]
    public async Task RecordFailureAsync_ExistingFailure_IncrementsRetryCount()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");

        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        _timeProvider.Advance(TimeSpan.FromMinutes(10));
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);

        var doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();

        doc["retryCount"].AsInt32.Should().Be(2);
        var count = await GetFailuresCollection(db)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        count.Should().Be(1, "upsert should not create duplicate documents");
    }

    [Fact]
    public async Task RecordFailureAsync_StoresErrorAndStackTrace()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        Exception capturedException;
        try
        {
            throw new InvalidOperationException("Detailed error message");
        }
        catch (Exception ex)
        {
            capturedException = ex;
        }

        await repo.RecordFailureAsync("SLItems", "ITEM01", "Historical", capturedException);

        var doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();

        doc["lastError"].AsString.Should().Be("Detailed error message");
        doc["lastStackTrace"]
            .AsString.Should()
            .Contain(nameof(RecordFailureAsync_StoresErrorAndStackTrace));
    }

    [Fact]
    public async Task RecordFailureAsync_ExponentialBackoff_CalculatedCorrectly()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");
        var baseTime = _timeProvider.GetUtcNow().UtcDateTime;

        // Retry 1: backoff = 5 * 2^0 = 5 min
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        var doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();
        doc["nextRetryAfter"].ToUniversalTime().Should().Be(baseTime.AddMinutes(5));

        // Retry 2: backoff = 5 * 2^1 = 10 min
        _timeProvider.Advance(TimeSpan.FromMinutes(6));
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();
        doc["nextRetryAfter"]
            .ToUniversalTime()
            .Should()
            .Be(_timeProvider.GetUtcNow().UtcDateTime.AddMinutes(10));

        // Retry 3: backoff = 5 * 2^2 = 20 min
        _timeProvider.Advance(TimeSpan.FromMinutes(11));
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();
        doc["nextRetryAfter"]
            .ToUniversalTime()
            .Should()
            .Be(_timeProvider.GetUtcNow().UtcDateTime.AddMinutes(20));

        // Retry 4: backoff = 5 * 2^3 = 40 min
        _timeProvider.Advance(TimeSpan.FromMinutes(21));
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        doc = await GetFailuresCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();
        doc["nextRetryAfter"]
            .ToUniversalTime()
            .Should()
            .Be(_timeProvider.GetUtcNow().UtcDateTime.AddMinutes(40));
    }

    [Fact]
    public async Task RecordFailureAsync_ExceedsMaxRetries_MovesToDeadLetter()
    {
        var db = _fixture.CreateFreshDatabase();
        var options = new IngestionRecoveryOptions { MaxRetries = 3 };
        var repo = CreateRepository(db, options);
        var exception = new InvalidOperationException("Persistent failure");

        for (var i = 0; i < 3; i++)
        {
            _timeProvider.Advance(TimeSpan.FromMinutes(60));
            await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        }

        var failureCount = await GetFailuresCollection(db)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        failureCount.Should().Be(0, "failure should be deleted after dead-lettering");

        var deadLetterCount = await GetDeadLetterCollection(db)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        deadLetterCount.Should().Be(1);
    }

    [Fact]
    public async Task RecordFailureAsync_ExceedsMaxRetries_DeadLetterHasCorrectFields()
    {
        var db = _fixture.CreateFreshDatabase();
        var options = new IngestionRecoveryOptions { MaxRetries = 2 };
        var repo = CreateRepository(db, options);
        var firstException = new InvalidOperationException("First error");
        var secondException = new InvalidOperationException("Second error");

        await repo.RecordFailureAsync("SLItems", "ITEM42", "Historical", firstException);
        var firstFailedAt = _timeProvider.GetUtcNow().UtcDateTime;

        _timeProvider.Advance(TimeSpan.FromMinutes(30));
        await repo.RecordFailureAsync("SLItems", "ITEM42", "Historical", secondException);
        var exhaustedAt = _timeProvider.GetUtcNow().UtcDateTime;

        var deadDoc = await GetDeadLetterCollection(db)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .FirstOrDefaultAsync();

        deadDoc.Should().NotBeNull();
        deadDoc["entityType"].AsString.Should().Be("SLItems");
        deadDoc["entityId"].AsString.Should().Be("ITEM42");
        deadDoc["source"].AsString.Should().Be("Historical");
        deadDoc["retryCount"].AsInt32.Should().Be(2);
        deadDoc["lastError"].AsString.Should().Be("Second error");
        deadDoc["firstFailedAt"].ToUniversalTime().Should().Be(firstFailedAt);
        deadDoc["exhaustedAt"].ToUniversalTime().Should().Be(exhaustedAt);
    }

    #endregion

    #region GetRetryableFailuresAsync

    [Fact]
    public async Task GetRetryableFailuresAsync_NoFailures_ReturnsEmpty()
    {
        var repo = CreateRepository();

        var result = await repo.GetRetryableFailuresAsync(10);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRetryableFailuresAsync_PendingWithPastRetryTime_ReturnsFailure()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");

        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);

        // Advance past the 5-minute backoff
        _timeProvider.Advance(TimeSpan.FromMinutes(6));

        var result = await repo.GetRetryableFailuresAsync(10);

        result.Should().HaveCount(1);
        result[0].EntityType.Should().Be("SLCustomers");
        result[0].EntityId.Should().Be("C001");
        result[0].Status.Should().Be("Pending");
    }

    [Fact]
    public async Task GetRetryableFailuresAsync_PendingWithFutureRetryTime_ReturnsEmpty()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");

        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);

        // Only advance 2 minutes — still within the 5-minute backoff
        _timeProvider.Advance(TimeSpan.FromMinutes(2));

        var result = await repo.GetRetryableFailuresAsync(10);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRetryableFailuresAsync_RespectsLimit()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");

        for (var i = 0; i < 5; i++)
        {
            await repo.RecordFailureAsync("SLCustomers", $"C00{i}", "Live", exception);
        }

        _timeProvider.Advance(TimeSpan.FromMinutes(6));
        var result = await repo.GetRetryableFailuresAsync(2);

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetRetryableFailuresAsync_OrdersByNextRetryAfterAscending()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);

        // Record first failure — nextRetryAfter = now + 5 min
        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", new Exception("Err"));
        _timeProvider.Advance(TimeSpan.FromMinutes(1));
        // Record second failure — nextRetryAfter = now + 5 min (1 min later)
        await repo.RecordFailureAsync("SLCustomers", "C002", "Live", new Exception("Err"));

        // Advance well past both
        _timeProvider.Advance(TimeSpan.FromMinutes(10));

        var result = await repo.GetRetryableFailuresAsync(10);

        result.Should().HaveCount(2);
        result[0].EntityId.Should().Be("C001");
        result[1].EntityId.Should().Be("C002");
    }

    #endregion

    #region RemoveAsync

    [Fact]
    public async Task RemoveAsync_ExistingFailure_DeletesDocument()
    {
        var db = _fixture.CreateFreshDatabase();
        var repo = CreateRepository(db);
        var exception = new InvalidOperationException("Fail");

        await repo.RecordFailureAsync("SLCustomers", "C001", "Live", exception);
        await repo.RemoveAsync("SLCustomers", "C001");

        var count = await GetFailuresCollection(db)
            .CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        count.Should().Be(0);
    }

    [Fact]
    public async Task RemoveAsync_NonExistentFailure_DoesNotThrow()
    {
        var repo = CreateRepository();

        var act = () => repo.RemoveAsync("SLCustomers", "NONEXISTENT");

        await act.Should().NotThrowAsync();
    }

    #endregion
}
