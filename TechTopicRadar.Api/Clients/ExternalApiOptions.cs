using System.ComponentModel.DataAnnotations;

namespace TechTopicRadar.Api.Clients;

// One subclass per API: options are looked up by type, so a shared class would mix up the settings.
public abstract class ExternalApiOptions
{
    [Required, Url]
    public string BaseUrl { get; set; } = "";

    public string ApiKey { get; set; } = "";
}
