using ChefExpress.Api.Extensions;
using ChefExpress.Application;
using ChefExpress.Infrastructure;

using Microsoft.AspNetCore.Diagnostics.HealthChecks;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment)
    .AddApiServices(builder.Configuration);

var app = builder.Build();

await app.Services.ApplyMigrationsIfEnabledAsync();
if (app.Environment.IsDevelopment())
    await app.Services.SeedDevelopmentDataIfEnabledAsync(); // test accounts, see README

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar  (interactive API docs)
}

app.UseCors(ServiceCollectionExtensions.FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Liveness: process is up. Readiness: database is reachable (used by Docker/K8s probes).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.Run();

// Exposes Program to integration tests (WebApplicationFactory<Program>)
public partial class Program;
