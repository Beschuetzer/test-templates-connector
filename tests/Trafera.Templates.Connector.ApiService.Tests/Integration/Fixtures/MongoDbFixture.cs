using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Testcontainers.MongoDb;

namespace Trafera.Templates.Connector.ApiService.Tests.Integration.Fixtures;

public sealed class MongoDbFixture : IAsyncLifetime
{
    private static bool _conventionsRegistered;
    private static readonly object ConventionLock = new();

    private readonly MongoDbContainer _container = new MongoDbBuilder("mongo:8.0").Build();

    public IMongoClient Client { get; private set; } = null!;

    public IMongoDatabase CreateFreshDatabase()
    {
        var dbName = $"test_{Guid.NewGuid():N}";
        return Client.GetDatabase(dbName);
    }

    public async Task InitializeAsync()
    {
        RegisterConventions();
        await _container.StartAsync().ConfigureAwait(false);
        Client = new MongoClient(_container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync().AsTask().ConfigureAwait(false);
    }

    // Matches the production conventions from Trafera.MongoDB.ConventionRegistration
    private static void RegisterConventions()
    {
        lock (ConventionLock)
        {
            if (_conventionsRegistered)
            {
                return;
            }

            var pack = new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreIfNullConvention(true),
                new IgnoreExtraElementsConvention(true),
                new EnumRepresentationConvention(BsonType.String),
            };
            ConventionRegistry.Register("TestConventions", pack, _ => true);

            BsonSerializer.TryRegisterSerializer(new GuidSerializer(BsonType.String));

            _conventionsRegistered = true;
        }
    }
}
