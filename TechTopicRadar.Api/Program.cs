using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TechTopicRadar.Api.Clients.GitHub;
using TechTopicRadar.Api.Clients.HackerNews;
using TechTopicRadar.Api.Clients.News;
using TechTopicRadar.Api.Infrastructure;
using TechTopicRadar.Api.Services;
using TechTopicRadar.Api.Statistics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        // Reports a validation error for a JSON body under the JSON field name, not the C# property name.
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The OpenAPI document reads these options, not the controllers' ones above.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());

    // The web default also accepts a number written as text, and the document would say "integer or string".
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecuritySchemeTransformer>();
});
builder.Services.AddHealthChecks();

builder.Services.AddExternalApi<GitHubClient, GitHubOptions>(builder.Configuration, GitHubClient.ApiName);
builder.Services.AddExternalApi<HackerNewsClient, HackerNewsOptions>(builder.Configuration, HackerNewsClient.ApiName);
builder.Services.AddExternalApi<NewsClient, NewsOptions>(builder.Configuration, NewsClient.ApiName);

builder.Services.AddHostedService<ExternalApiStartupCheck>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IAggregationService, AggregationService>();
builder.Services.AddSingleton<SourceFetcher>();

builder.Services.AddOptions<CacheSettings>()
    .Bind(builder.Configuration.GetSection(CacheSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddMemoryCache();
builder.Services.AddOptions<MemoryCacheOptions>()
    .Configure<IOptions<CacheSettings>>((cacheOptions, settings) => cacheOptions.SizeLimit = settings.Value.SizeLimit);

builder.Services.AddOptions<StatisticsOptions>()
    .Bind(builder.Configuration.GetSection(StatisticsOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<IStatisticsService, StatisticsService>();

builder.Services.AddOptions<PerformanceMonitorOptions>()
    .Bind(builder.Configuration.GetSection(PerformanceMonitorOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<PerformanceMonitor>();

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<DemoUserOptions>()
    .Bind(builder.Configuration.GetSection(DemoUserOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearerOptions, jwtOptions) =>
    {
        // Signature, issuer, audience and lifetime are checked by default.
        bearerOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwtOptions.Value.Issuer,
            ValidAudience = jwtOptions.Value.Audience,
            IssuerSigningKey = jwtOptions.Value.CreateSigningKey(),

            // The default accepts a token for 5 more minutes after its expiry.
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

// Limits token requests per client address, so a password cannot be guessed at speed.
builder.Services.AddOptions<TokenRateLimitOptions>()
    .Bind(builder.Configuration.GetSection(TokenRateLimitOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddRateLimiter(limiterOptions =>
{
    limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    limiterOptions.OnRejected = async (rejection, _) =>
    {
        var httpContext = rejection.HttpContext;

        if (rejection.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        // The framework has no standard texts for 429, so type and title are given here.
        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc6585#section-4",
                Title = "Too many requests",
                Status = StatusCodes.Status429TooManyRequests,
                Detail = "Too many token requests from this client. Try again later."
            }
        });
    };

    limiterOptions.AddPolicy(TokenRateLimitOptions.PolicyName, httpContext =>
    {
        var settings = httpContext.RequestServices.GetRequiredService<IOptions<TokenRateLimitOptions>>().Value;
        var clientAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(clientAddress, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PermitLimit,
            Window = TimeSpan.FromSeconds(settings.WindowSeconds)
        });
    });
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// First in the pipeline, so it also catches exceptions thrown by everything added after it.
app.UseExceptionHandler();

// An error response that would have no body gets a problem document too.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(scalarOptions =>
        scalarOptions.AddPreferredSecuritySchemes([BearerSecuritySchemeTransformer.SchemeName]));
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
