using Microsoft.Extensions.Options;
using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Statistics;

namespace TechTopicRadar.Api.Infrastructure;

public static class ExternalApiServiceCollectionExtensions
{
    private const string UserAgent = "TechTopicRadar/1.0";

    public static IServiceCollection AddExternalApi<TClient, TOptions>(
        this IServiceCollection services,
        IConfiguration configuration,
        string name)
        where TClient : class, IExternalApiClient
        where TOptions : ExternalApiOptions, new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection($"ExternalApis:{name}"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        IHttpClientBuilder httpClientBuilder = services.AddHttpClient<TClient>(name, (serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TOptions>>().Value;

            httpClient.BaseAddress = new Uri(options.BaseUrl);
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        // The library refuses a missing section too, but its message does not say which one.
        var resilienceSection = configuration.GetSection($"ExternalApis:{name}:Resilience");

        if (!resilienceSection.Exists())
        {
            throw new InvalidOperationException(
                $"The configuration section '{resilienceSection.Path}' is missing. Every external API needs its resilience settings.");
        }

        // Not chained: this call returns a different builder type.
        httpClientBuilder.AddStandardResilienceHandler(resilienceSection);

        // Added after the resilience handler, so it is closest to the network and times every retry on its own.
        httpClientBuilder.AddHttpMessageHandler(serviceProvider => new TimingHandler(
            name,
            serviceProvider.GetRequiredService<IStatisticsService>(),
            serviceProvider.GetRequiredService<TimeProvider>()));

        services.AddSingleton(new ExternalApiRegistration(name));

        services.AddTransient<IExternalApiClient>(serviceProvider => serviceProvider.GetRequiredService<TClient>());

        return services;
    }
}
