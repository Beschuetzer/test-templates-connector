namespace Trafera.Testing.Connector.ApiService.Tests.Integration.Fixtures;

[CollectionDefinition(Name)]
public sealed class MongoDbCollection : ICollectionFixture<MongoDbFixture>
{
    public const string Name = "MongoDB";
}
