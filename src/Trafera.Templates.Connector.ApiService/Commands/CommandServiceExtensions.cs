using System.Reflection;
using Trafera.Messaging.MassTransit;
using Trafera.Messaging.MassTransit.Options;

namespace Trafera.Templates.Connector.ApiService.Commands;

internal static class CommandServiceExtensions
{
    public static WebApplicationBuilder AddCommands(this WebApplicationBuilder builder)
    {
        var rabbitMqConnectionString = builder.Configuration.GetConnectionString("RabbitMQ");
        var serviceBusConnectionString = builder.Configuration.GetConnectionString("messaging-bus");

        builder.Services.AddMessagingMassTransit(
            options =>
            {
                options.ServiceName = "Templates-Connector";

                if (!string.IsNullOrWhiteSpace(rabbitMqConnectionString))
                {
                    options.ConnectionDetails =
                    [
                        new ConnectionDetail
                        {
                            ConnectionStrings = [rabbitMqConnectionString],
                            BrokerType = BrokerType.RabbitMq,
                        },
                    ];
                }
                else if (!string.IsNullOrWhiteSpace(serviceBusConnectionString))
                {
                    options.ConnectionDetails =
                    [
                        new ConnectionDetail
                        {
                            ConnectionStrings = [serviceBusConnectionString],
                            BrokerType = BrokerType.AzureServiceBus,
                        },
                    ];
                }
            },
            Assembly.GetExecutingAssembly()
        );

        return builder;
    }
}
