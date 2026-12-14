using System.Text;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Json;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace AgriConnect.Shared.Hosting;

/// <summary>
/// Cross-cutting setup shared by every microservice: controllers + JSON, ProblemDetails errors,
/// JWT authentication, Swagger, health checks, service registry and resilient internal HTTP clients.
/// Each service's Program.cs stays small and consistent.
/// </summary>
public static class ServiceDefaults
{
    public static WebApplicationBuilder AddAgriConnectServiceDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        var services = builder.Services;

        services.AddControllers().AddJsonOptions(o => AgriJson.Configure(o.JsonSerializerOptions));
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHealthChecks();
        services.AddEndpointsApiExplorer();
        services.AddAgriConnectSwagger(serviceName);
        services.AddAgriConnectJwtAuthentication(builder.Configuration);
        services.AddAuthorization();

        services.Configure<ServiceEndpointOptions>(builder.Configuration.GetSection(ServiceEndpointOptions.SectionName));
        services.Configure<InternalApiOptions>(builder.Configuration.GetSection(InternalApiOptions.SectionName));
        services.AddSingleton(new ServiceIdentity(serviceName));
        services.AddTransient<InternalApiKeyHandler>();
        services.AddInternalServiceClient<IActivityLogger, RemoteActivityLogger>("Admin");

        return builder;
    }

    public static WebApplication UseAgriConnectServiceDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health");
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
        return app;
    }

    /// <summary>
    /// Registers a typed client for calling another AgriConnect service: base address from the
    /// service registry, internal API key header, retries / circuit breaker / timeouts.
    /// </summary>
    public static IHttpClientBuilder AddInternalServiceClient<TClient, TImplementation>(
        this IServiceCollection services, string targetService)
        where TClient : class
        where TImplementation : class, TClient
    {
        var builder = services
            .AddHttpClient<TClient, TImplementation>((sp, http) =>
            {
                var endpoints = sp.GetRequiredService<IOptions<ServiceEndpointOptions>>().Value;
                http.BaseAddress = new Uri(endpoints.Get(targetService).TrimEnd('/') + "/");
            })
            .AddHttpMessageHandler<InternalApiKeyHandler>();

        // Retries only for safe (GET) calls so POST/PUT are never duplicated; circuit breaker + timeouts for all.
        builder.AddStandardResilienceHandler(o => o.Retry.DisableForUnsafeHttpMethods());
        return builder;
    }

    public static IServiceCollection AddAgriConnectJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be configured and at least 32 characters long.");

        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = AgriClaims.Name,
                    RoleClaimType = AgriClaims.Role
                };
            });
        return services;
    }

    public static IServiceCollection AddAgriConnectSwagger(this IServiceCollection services, string serviceName)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = $"AgriConnect {serviceName} API",
                Version = "v1",
                Description = $"{serviceName} microservice of the AgriConnect service-oriented platform."
            });
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the token returned by POST /api/auth/login (Admin service)."
            });
            c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
            });
        });
        return services;
    }
}
