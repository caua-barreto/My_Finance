// =====================================================================
// FAKE HTTP HANDLER (internet falsa: responde por trecho da URL)
// =====================================================================

using System.Net;
using System.Text;

namespace MyFinance.Tests.Support;

/// <summary>Responde por trecho da URL e conta as chamadas. Rota fora do mapa = 500.</summary>
public class FakeHttpHandler(Dictionary<string, string> responses) : HttpMessageHandler
{
    public List<string> Requests { get; } = [];
    public HashSet<string> Offline { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var url = request.RequestUri!.ToString();
        Requests.Add(url);
        var key = responses.Keys.FirstOrDefault(url.Contains);
        if (key is null || Offline.Contains(key))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responses[key], Encoding.UTF8, "application/json"),
        });
    }
}
