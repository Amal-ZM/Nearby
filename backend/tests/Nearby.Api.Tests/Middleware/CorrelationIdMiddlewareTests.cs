using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Nearby.Api.Middleware;
using Xunit;

namespace Nearby.Api.Tests.Middleware;

/// <summary>
/// Runs <see cref="CorrelationIdMiddleware"/> through a real <see cref="TestServer"/> pipeline
/// rather than invoking it against a bare <c>DefaultHttpContext</c>, since the
/// <c>Response.OnStarting</c> callback this middleware relies on (plan.md §12) is only reliably
/// fired by an actual server response pipeline.
/// </summary>
public class CorrelationIdMiddlewareTests : IAsyncLifetime
{
    private IHost _host = default!;
    private HttpClient _client = default!;
    private string? _correlationIdSeenInsidePipeline;

    public async Task InitializeAsync()
    {
        _host = await new HostBuilder()
            .ConfigureWebHost(webHost =>
            {
                webHost.UseTestServer();
                webHost.Configure(app =>
                {
                    app.UseMiddleware<CorrelationIdMiddleware>();
                    app.Run(context =>
                    {
                        _correlationIdSeenInsidePipeline = context.GetCorrelationId();
                        return Task.CompletedTask;
                    });
                });
            })
            .StartAsync();

        _client = _host.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
    }

    [Fact]
    public async Task Request_WithNoInboundHeader_GeneratesAndEchoesCorrelationId()
    {
        var response = await _client.GetAsync("/");

        response.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var values).Should().BeTrue();
        var headerValue = values!.Single();

        headerValue.Should().NotBeNullOrWhiteSpace();
        _correlationIdSeenInsidePipeline.Should().Be(headerValue);
    }

    [Fact]
    public async Task Request_WithInboundHeader_PropagatesTheSameCorrelationId()
    {
        const string inboundId = "test-correlation-id-123";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, inboundId);

        var response = await _client.SendAsync(request);

        response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single().Should().Be(inboundId);
        _correlationIdSeenInsidePipeline.Should().Be(inboundId);
    }
}
