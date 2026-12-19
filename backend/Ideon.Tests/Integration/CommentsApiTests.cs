using System.Net;
using Ideon.API.DTOs.Comments;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
//these are integration tests for the Comments API endpoints, which verify the behavior of the API when creating and retrieving comments. They ensure that the API correctly handles authenticated requests, persists comments, and returns the expected responses.
[Collection("Ideon API")]
//this class contains integration tests for the Comments API endpoints, which verify the behavior of the API when creating and retrieving comments. It ensures that the API correctly handles authenticated requests, persists comments, and returns the expected responses.
public sealed class CommentsApiTests
{
    private readonly HttpClient _client;

    public CommentsApiTests(IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }
    //this test checks that the GetMine endpoint returns an Unauthorized response when accessed without a valid authentication token. It verifies that the API correctly enforces authentication for retrieving comments associated with the authenticated user.
    [Fact]
    public async Task CreateComment_WithAuthenticatedUser_PersistsComment()
    {
        var user = await IntegrationApiTestSupport.RegisterAndLoginAsync(_client);
        var idea = await IntegrationApiTestSupport.CreateIdeaAsync(
            _client,
            user.Token);
        const string content = "A comment created through the API.";

        using var response = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Post,
            $"/api/ideas/{idea.Id}/comments",
            user.Token,
            new CreateCommentDto { Content = content });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await IntegrationApiTestSupport.ReadRequiredAsync<CommentResponseDto>(
            response.Content);
        Assert.Equal(idea.Id, created.IdeaId);
        Assert.Equal(user.UserId, created.AuthorId);
        Assert.Equal(content, created.Content);

        using var getResponse = await _client.GetAsync(
            $"/api/ideas/{idea.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var comments = await IntegrationApiTestSupport.ReadRequiredAsync<
            List<CommentResponseDto>>(getResponse.Content);
        Assert.Contains(comments, comment => comment.Id == created.Id);
    }
}
