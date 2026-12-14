using System.Net;
using System.Text;

namespace TechTopicRadar.Tests.Fakes;

public class SequenceHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<(HttpStatusCode StatusCode, string Body)> _responses;

    public SequenceHttpMessageHandler(params (HttpStatusCode StatusCode, string Body)[] responses)
    {
        _responses = new Queue<(HttpStatusCode StatusCode, string Body)>(responses);
    }

    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;

        // The last response stays in the queue, so it repeats for every further request.
        var (statusCode, body) = _responses.Count > 1 ? _responses.Dequeue() : _responses.Peek();

        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        return Task.FromResult(response);
    }
}
