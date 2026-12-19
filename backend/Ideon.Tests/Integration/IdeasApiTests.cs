
using System.Net;
using System.Text.Json;
using Ideon.API.DTOs.Ideas;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
[Collection("Ideon API")]
public sealed class IdeasApiTests
{
    private readonly HttpClient _client;

    public IdeasApiTests(IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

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
    //this test checks that the GetIdeas endpoint returns an OK response with a JSON array when accessed without authentication. It verifies that the API correctly handles unauthenticated requests for retrieving ideas.
    [Fact]
    public async Task CreateIdea_WithAuthenticatedUser_PersistsIdea()
    {
        var user = await IntegrationApiTestSupport.RegisterAndLoginAsync(_client);
        var title = $"Integration idea {Guid.NewGuid():N}";
        var dto = new CreateIdeaDto
        {
            Title = title,
            Description = "Created by an authenticated integration test.",
            CategoryId = 2,
            LookingForBuilder = true
        };

        using var response = await IntegrationApiTestSupport.SendAuthenticatedAsync(
            _client,
            HttpMethod.Post,
            "/api/Ideas",
            user.Token,
            dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await IntegrationApiTestSupport.ReadRequiredAsync<IdeaResponseDto>(
            response.Content);
        Assert.Equal(title, created.Title);
        Assert.Equal(user.UserId, created.AuthorId);
        Assert.Equal(2, created.CategoryId);

        using var getResponse = await _client.GetAsync($"/api/Ideas/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var persisted = await IntegrationApiTestSupport.ReadRequiredAsync<IdeaResponseDto>(
            getResponse.Content);
        Assert.Equal(created.Id, persisted.Id);
        Assert.Equal(title, persisted.Title);
    }
}
