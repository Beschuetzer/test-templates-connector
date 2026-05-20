#pragma warning disable AZPROVISION001  // Azure.Provisioning.Network APIs are in preview
#pragma warning disable ASPIREAZURE003  // Aspire Azure Virtual Network APIs are in preview

var builder = DistributedApplication.CreateBuilder(args);
var isRunMode = builder.ExecutionContext.IsRunMode;

const string applicationTagKey = "app";
const string applicationTagValue = "Templates-Connector";

var mongoUser = builder.AddParameter("mongo-user", "mongoadmin");
var mongoPassword = builder.AddParameter("mongo-password", "mongoadmin", secret: true);
var templatesConnectorDatabaseName = "templates-connector-db";
var serviceBusName = "messaging-bus";

var apiService = builder
    .AddProject<Projects.Trafera_Templates_Connector_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

if (isRunMode)
{
    var mongo = builder
        .AddMongoDB("mongo", userName: mongoUser, password: mongoPassword)
        .WithMongoExpress()
        .WithLifetime(ContainerLifetime.Persistent);
    var mongodb = mongo.AddDatabase(templatesConnectorDatabaseName);

    var rabbitUsername = builder.AddParameter("rabbit-user", "admin");
    var rabbitPassword = builder.AddParameter("rabbit-password", "admin", secret: true);
    var rabbitMq = builder
        .AddRabbitMQ("RabbitMQ", rabbitUsername, rabbitPassword)
        .WithManagementPlugin()
        .WithLifetime(ContainerLifetime.Persistent);

    apiService.WithReference(rabbitMq).WaitFor(mongo).WaitFor(rabbitMq).WithReference(mongodb);
}
else
{
    var serviceBusConnectionString = builder.AddParameter(
        "service-bus-connection-string",
        secret: true
    );
    var mongoConnectionString = builder.AddParameter("mongo-connection-string", secret: true);
    var envBuilder = builder.AddAzureContainerAppEnvironment("env");

    apiService
        .WithEnvironment($"ConnectionStrings__{serviceBusName}", serviceBusConnectionString)
        .WithEnvironment(
            $"ConnectionStrings__{templatesConnectorDatabaseName}",
            mongoConnectionString
        )
        .PublishAsAzureContainerApp(
            (infra, app) => app.Tags[applicationTagKey] = applicationTagValue
        );
}

builder.Build().Run();
