using TechTopicRadar.Api.Clients;

namespace TechTopicRadar.Api.Infrastructure;

public class ExternalApiStartupCheck : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExternalApiStartupCheck> _logger;

    public ExternalApiStartupCheck(IServiceScopeFactory scopeFactory, ILogger<ExternalApiStartupCheck> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // This service is a singleton and the clients are transient, so they are resolved in a scope.
        using var scope = _scopeFactory.CreateScope();
        var clients = scope.ServiceProvider.GetServices<IExternalApiClient>();

        foreach (var client in clients)
        {
            if (!client.IsConfigured)
            {
                _logger.LogWarning(
                    "External API {Source} is not configured and will be skipped. Set its ApiKey under ExternalApis to enable it.",
                    client.Name);
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
