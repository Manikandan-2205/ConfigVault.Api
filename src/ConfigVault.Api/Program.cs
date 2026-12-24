using ConfigVault.Api.Extensions;
using ConfigVault.Api.Middleware;
using ConfigVault.Api.Services;
using ConfigVault.Application;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Options;
using ConfigVault.Infrastructure;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
        .WriteTo.File(
            path: Path.Combine(AppContext.BaseDirectory, "logs", "configvault-api-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}"));

    // Strongly-typed configuration options
    builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
    builder.Services.Configure<SecurityOptions>(builder.Configuration.GetSection(SecurityOptions.SectionName));

    // Clean Architecture registration: Application (use cases) + Infrastructure (EF Core & crypto) + Api (HTTP & security)
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, HttpCurrentUserService>();
    builder.Services.AddConfigVaultApplication();
    builder.Services.AddConfigVaultInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());
    builder.Services.AddConfigVaultApiSecurity(builder.Configuration);

    builder.Services.AddControllers();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    // Apply EF Core migrations and bootstrap System Admin group/user on startup
    await app.Services.InitializeConfigVaultDatabaseAsync(app.Configuration, app.Environment.IsDevelopment());

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();
    app.UseExceptionHandler();
    app.UseMiddleware<SecurityHeadersMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "ConfigVault API v1"));
    }

    app.UseHttpsRedirection();
    app.UseCors(CorsExtensions.ConfiguredOriginsPolicy);
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ConfigVault.Api terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
