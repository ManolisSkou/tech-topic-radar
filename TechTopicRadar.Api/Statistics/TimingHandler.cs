namespace TechTopicRadar.Api.Statistics;

// The duration ends when the response headers arrive; reading the body happens later, in the client.
public class TimingHandler : DelegatingHandler
{
    private readonly string _apiName;
    private readonly IStatisticsService _statistics;
    private readonly TimeProvider _timeProvider;

    public TimingHandler(string apiName, IStatisticsService statistics, TimeProvider timeProvider)
    {
        _apiName = apiName;
        _statistics = statistics;
        _timeProvider = timeProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var startedAt = _timeProvider.GetTimestamp();

        HttpResponseMessage response;

        try
        {
            response = await base.SendAsync(request, cancellationToken);
        }
        catch
        {
            // A request that threw still was a request, so it is recorded as failed.
            _statistics.Record(_apiName, _timeProvider.GetElapsedTime(startedAt), succeeded: false);

            throw;
        }

        _statistics.Record(_apiName, _timeProvider.GetElapsedTime(startedAt), response.IsSuccessStatusCode);

        return response;
    }
}
