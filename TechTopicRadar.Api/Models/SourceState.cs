namespace TechTopicRadar.Api.Models;

/// <summary>
/// How the data of one source was obtained for a response, or why there is none.
/// </summary>
public enum SourceState
{
    Live,
    Cached,
    Stale,
    Failed,
    NotConfigured
}
