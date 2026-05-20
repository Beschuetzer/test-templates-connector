using Trafera.GraphQL;

namespace Trafera.Templates.Connector.ApiService.Query;

internal static class QueryServiceExtensions
{
    public static IServiceCollection AddQueryServices(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddTraferaGraphQL(configuration).AddQueryType<Query>();

        return services;
    }
}
