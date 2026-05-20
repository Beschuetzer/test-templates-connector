using Trafera.Connector.Abstractions.Infrastructure;
using Trafera.MongoDB;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.Interfaces;
using Trafera.Templates.Connector.ApiService.Infrastructure.Repositories.MongoDB;

namespace Trafera.Templates.Connector.ApiService.Infrastructure;

internal static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddTraferaMongoConventions();

        services.AddScoped<IRawDataRepository, MongoRawDataRepository>();

        services.AddScoped<IIngestionFailureRepository, MongoIngestionFailureRepository>();
        services.AddScoped<IDeadLetterReadRepository, MongoDeadLetterRepository>();
        services.AddScoped<IBackfillStateReadRepository, MongoBackfillStateRepository>();

        services.AddHostedService<MongoIndexInitializer>();

        return services;
    }
}
