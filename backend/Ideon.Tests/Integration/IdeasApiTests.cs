
using System.Net;
using System.Text.Json;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
//this class contains integration tests for the Ideas API endpoints. It uses the IdeonWebApplicationFactory to create an in-memory test server and an HttpClient to send requests to the API. The tests verify that the API returns the expected status codes and response formats for the /api/Ideas endpoint.
[Collection("Ideon API")]
public sealed class IdeasApiTests
{
    private readonly HttpClient _client;
    //the constructor takes an IdeonWebApplicationFactory instance as a parameter, which is used to create an HttpClient for sending requests to the API. The factory ensures that the same instance of the test server is used for all tests in the test suite.
    public IdeasApiTests(IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }
    //this test verifies that the GET /api/Ideas endpoint returns a 200 OK status code and a JSON array in the response body. It sends a GET request to the endpoint, checks the status code and content type, and parses the response body as a JSON document to ensure that it is an array.
    [Fact]
    public async Task GetIdeas_ReturnsOkAndJsonArray()
    {
        using var response = await _client.GetAsync("/api/Ideas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType
        );

        await using var content =
            await response.Content.ReadAsStreamAsync();

        using var document =
            await JsonDocument.ParseAsync(content);

        Assert.Equal(
            JsonValueKind.Array,
            document.RootElement.ValueKind
        );
    }
    //this test verifies that the GET /api/Ideas endpoint does not return a server error (status code 500 or higher). It sends a GET request to the endpoint and checks that the status code is less than 500, indicating that the server did not encounter an unexpected error while processing the request.
    [Fact]
    public async Task GetIdeas_DoesNotReturnServerError()
    {
        using var response = await _client.GetAsync("/api/Ideas");

        Assert.True(
            (int)response.StatusCode < 500,
            $"Unexpected server error: {(int)response.StatusCode}"
        );
    }
}
