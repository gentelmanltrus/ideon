using System.Net.Http.Headers;
using System.Net.Http.Json;
using Ideon.API.DTOs.Auth;
using Ideon.API.DTOs.Ideas;

namespace Ideon.Tests.Integration;
//these are helper methods for integration tests that provide common functionality for registering and logging in users, creating ideas, sending authenticated requests, and reading responses. They simplify the process of setting up test scenarios and interacting with the API during integration testing.
internal static class IntegrationApiTestSupport
{   
    //this method registers a new user and logs them in, returning the AuthResponseDto containing the user ID and username. It simplifies the process of obtaining an authenticated user for integration tests.
    public static async Task<AuthResponseDto> RegisterAndLoginAsync(HttpClient client)
    {
        var username = $"integration-{Guid.NewGuid():N}";
        const string password = "Integration-test-password-1!";
        var registerDto = new RegisterDto
        {
            Username = username,
            Email = $"{username}@example.test",
            Password = password
        };

        using var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            registerDto);
        registerResponse.EnsureSuccessStatusCode();

        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto
            {
                UsernameOrEmail = username,
                Password = password
            });
        loginResponse.EnsureSuccessStatusCode();

        return await ReadRequiredAsync<AuthResponseDto>(loginResponse.Content);
    }
    //this method creates a new idea using the provided token for authentication and returns the IdeaResponseDto containing the created idea's details. It simplifies the process of creating ideas for integration tests.
    public static async Task<IdeaResponseDto> CreateIdeaAsync(
        HttpClient client,
        string token,
        bool lookingForBuilder = true)
    {
        var dto = new CreateIdeaDto
        {
            Title = $"Integration idea {Guid.NewGuid():N}",
            Description = "Created by an integration test.",
            CategoryId = 2,
            LookingForBuilder = lookingForBuilder
        };

        using var response = await SendAuthenticatedAsync(
            client,
            HttpMethod.Post,
            "/api/Ideas",
            token,
            dto);
        response.EnsureSuccessStatusCode();

        return await ReadRequiredAsync<IdeaResponseDto>(response.Content);
    }
    //this method sends an authenticated HTTP request to the specified path using the provided token and optional request body. It simplifies the process of making authenticated requests during integration tests.
    public static async Task<HttpResponseMessage> SendAuthenticatedAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string token,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }
    //this method reads the response content as JSON and deserializes it into the specified type T. It throws an InvalidOperationException if the response body does not contain the expected type, ensuring that the test fails if the response is not as expected.
    public static async Task<T> ReadRequiredAsync<T>(HttpContent content)
    {
        return await content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException(
                $"Response body did not contain a {typeof(T).Name}.");
    }
}
