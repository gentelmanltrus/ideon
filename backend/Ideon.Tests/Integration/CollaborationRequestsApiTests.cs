
using System.Net;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
//this class contains integration tests for the Collaboration Requests API endpoints. It uses the IdeonWebApplicationFactory to create an in-memory test server and an HttpClient to send requests to the API. The tests verify that the API returns the expected status codes for the /api/collaboration-requests/mine endpoint.
[Collection("Ideon API")]
public sealed class CollaborationRequestsApiTests
{
    private readonly HttpClient _client;

    public CollaborationRequestsApiTests(
        IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }
//this test verifies that the GET /api/collaboration-requests/mine endpoint returns a 401 Unauthorized status code when no authentication token is provided. It sends a GET request to the endpoint and checks that the status code is 401, indicating that the request was not authorized due to missing or invalid credentials.
    [Fact]
    public async Task GetMine_WithoutToken_ReturnsUnauthorized()
    {
        using var response =
            await _client.GetAsync(
                "/api/collaboration-requests/mine"
            );

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode
        );
    }
}
