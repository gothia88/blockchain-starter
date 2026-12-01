using System.Text.Json.Serialization;
using BlockchainStarter.Api.Endpoints;
using BlockchainStarter.Api.Infrastructure;
using BlockchainStarter.Application;
using BlockchainStarter.Infrastructure;
using BlockchainStarter.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<BlockchainDbContext>("database");

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("blockchain-starter"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation());

if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
{
    builder.Services.AddOpenTelemetry().UseOtlpExporter();
}

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    BlockchainDbContext database = scope.ServiceProvider.GetRequiredService<BlockchainDbContext>();
    await database.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

app.MapBlockchainEndpoints();
app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.Run();

public partial class Program;
