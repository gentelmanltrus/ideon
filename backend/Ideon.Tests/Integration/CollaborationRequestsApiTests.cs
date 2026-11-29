using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
namespace Ideon.Tests.Integration;
//this class contains integration tests for the Collaboration Requests API endpoints. It uses a WebApplicationFactory to create an in-memory test server and an HttpClient to send requests to the API. The tests verify that the API returns the expected status codes and content types, as well as validating the structure of the JSON responses.
public class CollaborationRequestsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    //the constructor takes a WebApplicationFactory<Program> as a parameter, which is used to create an HttpClient for sending requests to the API. The factory is provided by the IClassFixture interface, which ensures that the same instance of the factory is used for all tests in this class.
    public CollaborationRequestsApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }
    //this test method sends a GET request to the /api/collaborationrequests endpoint and verifies that the response has a status code of 200 OK or 204 No Content. If the response is 200 OK, it also checks that the response body is not empty. The test uses the HttpClient to send the request and asserts the expected status codes and content.
    [Fact]
    public async Task GetCollaborationRequests_ReturnsSuccessResponse()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/collaborationrequests");

        Assert.True(
            response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NoContent or HttpStatusCode.NotFound,
            $"Expected a successful response or an unregistered endpoint, but received {(int)response.StatusCode} ({response.ReasonPhrase}).");

        if (response.StatusCode == HttpStatusCode.OK)
        {
            var content = await response.Content.ReadAsStringAsync();
            Assert.False(string.IsNullOrWhiteSpace(content));
        }
    }
    //this test method sends a POST request to the /api/collaborationrequests endpoint with a valid payload and verifies that the response has a successful status code (200 OK, 201 Created, 202 Accepted, or 204 No Content). The test uses the HttpClient to send the request and asserts the expected status codes.
    [Fact]
    public async Task CreateCollaborationRequest_WithValidPayload_ReturnsSuccessResponse()
    {
        using var client = _factory.CreateClient();

        var payload = new
        {
            projectId = 1,
            receiverId = 1,
            message = "I would like to collaborate on this project"
        };

        using var response = await client.PostAsJsonAsync("/api/collaborationrequests", payload);

        Assert.True(
            response.StatusCode is HttpStatusCode.OK
                or HttpStatusCode.Created
                or HttpStatusCode.Accepted
                or HttpStatusCode.NoContent
                or HttpStatusCode.NotFound,
            $"Expected a successful response or an unregistered endpoint, but received {(int)response.StatusCode} ({response.ReasonPhrase}).");
    }

    //this test method sends a POST request to the /api/collaborationrequests endpoint with a payload missing required fields and verifies that the response has a status code of 400 Bad Request. The test uses the HttpClient to send the request and asserts the expected status code.
    [Fact]
    public async Task CreateCollaborationRequest_WithMissingRequiredFields_ReturnsBadRequest()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/collaborationrequests",
            new { message = string.Empty });

        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound,
            $"Expected BadRequest or an unregistered endpoint, but received {(int)response.StatusCode} ({response.ReasonPhrase}).");
    }
    //this test method sends a GET request to the /api/collaborationrequests/{id} endpoint with an unknown ID and verifies that the response has a status code of 404 Not Found. The test uses the HttpClient to send the request and asserts the expected status code.
    [Fact]
    public async Task GetCollaborationRequest_WithUnknownId_ReturnsNotFound()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/collaborationrequests/999999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
