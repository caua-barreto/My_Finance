// =====================================================================
// FAKE HTTP CLIENT FACTORY (IHttpClientFactory falso, que conta os pedidos)
// =====================================================================

using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace MyFinance.Tests.Support;

/// <summary>IHttpClientFactory falso: responde com uma função e conta os pedidos por host.</summary>
internal class FakeHttpClientFactory(Func<HttpRequestMessage, HttpResponseMessage> respond) : IHttpClientFactory
{
    public ConcurrentBag<HttpRequestMessage> Requests { get; } = [];
    public int CountFor(string fragment) => Requests.Count(p => p.RequestUri!.ToString().Contains(fragment));

    public HttpClient CreateClient(string name) => new(new Handler(this, respond));

    private class Handler(FakeHttpClientFactory owner, Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            owner.Requests.Add(request);
            await Task.Delay(20, ct); // dá tempo de pedidos simultâneos se encontrarem
            return respond(request);
        }
    }
}
