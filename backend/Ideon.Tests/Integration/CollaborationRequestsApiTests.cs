
using System.Net;
using Ideon.API.DTOs.CollaborationRequests;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
[Collection("Ideon API")]
public sealed class CollaborationRequestsApiTests
{
    private readonly HttpClient _client;

    public CollaborationRequestsApiTests(
        IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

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
    //this test checks that the GetMine endpoint returns an Unauthorized response when accessed without a valid authentication token. It verifies that the API correctly enforces authentication for retrieving collaboration requests associated with the authenticated user.
    [Fact]
    public async Task AcceptedRequest_AllowsParticipantsToExchangeMessages()
    {
        var author = await IntegrationApiTestSupport.RegisterAndLoginAsync(_client);
        var builder = await IntegrationApiTestSupport.RegisterAndLoginAsync(_client);
        var idea = await IntegrationApiTestSupport.CreateIdeaAsync(
            _client,
            author.Token);

        using var requestResponse = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Post,
            $"/api/ideas/{idea.Id}/collaboration-requests",
            builder.Token);
        Assert.Equal(HttpStatusCode.Created, requestResponse.StatusCode);
        var request = await IntegrationApiTestSupport.ReadRequiredAsync<
            CollaborationRequestResponseDto>(requestResponse.Content);

        using var statusResponse = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Patch,
            $"/api/collaboration-requests/{request.Id}/status",
            author.Token,
            new UpdateCollaborationRequestStatusDto { Status = "Accepted" });
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        var accepted = await IntegrationApiTestSupport.ReadRequiredAsync<
            CollaborationRequestResponseDto>(statusResponse.Content);
        Assert.Equal("Accepted", accepted.Status);

        const string messageContent = "Let's build this together.";
        using var messageResponse = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Post,
            $"/api/collaboration-requests/{request.Id}/messages",
            builder.Token,
            new CreateCollaborationMessageDto { Content = messageContent });
        Assert.Equal(HttpStatusCode.Created, messageResponse.StatusCode);
        var message = await IntegrationApiTestSupport.ReadRequiredAsync<
            CollaborationMessageResponseDto>(messageResponse.Content);
        Assert.Equal(request.Id, message.CollaborationRequestId);
        Assert.Equal(builder.UserId, message.SenderId);
        Assert.Equal(messageContent, message.Content);

        using var messagesResponse = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Get,
            $"/api/collaboration-requests/{request.Id}/messages",
            author.Token);
        Assert.Equal(HttpStatusCode.OK, messagesResponse.StatusCode);
        var messages = await IntegrationApiTestSupport.ReadRequiredAsync<
            List<CollaborationMessageResponseDto>>(messagesResponse.Content);
        Assert.Contains(messages, item => item.Id == message.Id);
    }
}
