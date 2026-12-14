using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Statistics;

public interface IStatisticsService
{
    void Record(string apiName, TimeSpan duration, bool succeeded);

    IReadOnlyList<ApiStatistics> GetSnapshot();

    IReadOnlyList<RecentPerformance> GetRecentPerformance();
}
