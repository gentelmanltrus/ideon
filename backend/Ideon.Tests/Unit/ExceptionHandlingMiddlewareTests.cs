using System.Text.Json;
using Ideon.API.Exceptions;
using Ideon.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ideon.Tests.Unit;
//tests for the ExceptionHandlingMiddleware class, which handles exceptions thrown during request processing and maps them to appropriate HTTP responses.
public class ExceptionHandlingMiddlewareTests
{   
    //this test checks that the InvokeAsync method of the ExceptionHandlingMiddleware correctly maps different exceptions to the expected HTTP status codes and response messages. It verifies that the middleware handles various exception scenarios and returns the appropriate responses to the client.
    [Theory]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(400)]
    [InlineData(500)]
    public async Task InvokeAsync_MapsExceptionsToExpectedResponses(int expectedStatusCode)
    {
        var exception = CreateException(expectedStatusCode);
        var context = new DefaultHttpContext();
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal("application/json", context.Response.ContentType);

        responseBody.Position = 0;
        using var json = await JsonDocument.ParseAsync(responseBody);
        var response = json.RootElement;
        Assert.Equal(expectedStatusCode, response.GetProperty("statusCode").GetInt32());
        Assert.Equal(
            expectedStatusCode == 500
                ? "An unexpected server error occurred."
                : exception.Message,
            response.GetProperty("message").GetString());
    }
    //this method creates an exception instance based on the provided HTTP status code. It allows you to simulate different exception scenarios for testing purposes, enabling you to verify that the ExceptionHandlingMiddleware correctly maps exceptions to the expected HTTP responses.
    private static Exception CreateException(int statusCode)
    {
        return statusCode switch
        {
            404 => new IdeaNotFoundException(7),
            409 => new CollaborationRequestConflictException("Request conflicts."),
            400 => new ArgumentOutOfRangeException("page"),
            _ => new InvalidOperationException("Details should not be exposed.")
        };
    }
}
