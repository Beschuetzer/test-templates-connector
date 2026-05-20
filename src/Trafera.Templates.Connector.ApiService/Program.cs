using System.Reflection;
using MongoDB.Driver;
using Trafera.Aspire.ServiceDefaults;
using Trafera.BackgroundTasks.Extensions;
using Trafera.Connector.Abstractions;
using Trafera.Connector.Abstractions.Recovery;
using Trafera.GraphQL;
using Trafera.Messaging.MediatR;
using Trafera.Templates.Connector.ApiService.Commands;
using Trafera.Templates.Connector.ApiService.Infrastructure;
using Trafera.Templates.Connector.ApiService.Query;

var builder = WebApplication.CreateBuilder(args);

// --- Aspire service defaults (OTEL, service discovery, resilience, health checks) ---
builder.AddServiceDefaults();

// --- MongoDB via Aspire client integration ---
builder.AddMongoDBClient(
    "templates-connector-db",
    settings =>
    {
        settings.DisableTracing = true;
    }
);
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase("templates-connector-db")
);

// --- Infrastructure (MongoDB conventions, repositories) ---
builder.Services.AddInfrastructure();

// --- TimeProvider for testable time abstraction ---
builder.Services.AddSingleton(TimeProvider.System);

// --- Add your library of choice here (ACL layer — registers HTTP client, token provider, MediatR for Templates handlers) ---
//builder.Services.AddMyLibraryOfChoice(builder.Configuration);

// --- MediatR for connector-specific handlers and validators ---
builder.Services.AddMessagingMediatR(
    assemblies: [Assembly.GetExecutingAssembly(), typeof(PollIngestionRecoveryHandler).Assembly]
);

// --- Ingestion recovery factory (populate with entity registrations as you add entity types) ---
builder.Services.AddSingleton(new IngestionRecoveryFactory());

// --- Ingestion (sweepers, sync retry, entity ingestion service) ---
builder.Services.AddBackgroundTasks(builder.Configuration);

// --- Commands (MassTransit + RabbitMQ consumers) ---
builder.AddCommands();

// --- Query (GraphQL schema) ---
builder.Services.AddQueryServices(builder.Configuration);

builder.Services.AddProblemDetails();

var razorBuilder = builder.Services.AddRazorPages().WithRazorPagesRoot("/Dashboard/Pages");

if (builder.Environment.IsDevelopment())
{
    razorBuilder.AddRazorRuntimeCompilation();
}

var app = builder.Build();

app.UseExceptionHandler();

app.UseStaticFiles();
app.MapRazorPages();

app.MapTraferaGraphQL();
app.MapDefaultEndpoints();
app.MapSourceProbeHealthChecks(builder.Configuration);
app.Run();
