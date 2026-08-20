using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Nearby.Api.Middleware;
using Nearby.Application.Exceptions;
using Xunit;

namespace Nearby.Api.Tests.Middleware;

public class GlobalExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithAppException_ReturnsItsStatusCodeAndErrorCode_NotAGenericOne()
    {
        var context = CreateContext();
        var middleware = new GlobalExceptionHandlingMiddleware(
            next: _ => throw new ValidationAppException("RADIUS_OUT_OF_RANGE", "Radius must be one of the preset values."),
            logger: NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        context.Response.ContentType.Should().Be("application/problem+json");

        var body = await ReadBody(context);
        body.ErrorCode.Should().Be("RADIUS_OUT_OF_RANGE");
        body.Detail.Should().Be("Radius must be one of the preset values.");
        body.CorrelationId.Should().Be(context.GetCorrelationId());
    }

    [Fact]
    public async Task InvokeAsync_WithUnexpectedException_Returns500WithGenericMessage_NeverTheRawExceptionMessage()
    {
        var context = CreateContext();
        const string sensitiveDetail = "Connection string password=SuperSecret123 failed";
        var middleware = new GlobalExceptionHandlingMiddleware(
            next: _ => throw new InvalidOperationException(sensitiveDetail),
            logger: NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(500);

        var body = await ReadBody(context);
        body.ErrorCode.Should().Be("INTERNAL_ERROR");
        body.Detail.Should().NotContain(sensitiveDetail);
        body.Detail.Should().NotContain("SuperSecret123");
        body.CorrelationId.Should().Be(context.GetCorrelationId());
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items[CorrelationIdMiddleware.ItemsKey] = Guid.NewGuid().ToString();
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<ApiErrorResponse> ReadBody(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8);
        var json = await reader.ReadToEndAsync();
        return JsonSerializer.Deserialize<ApiErrorResponse>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
