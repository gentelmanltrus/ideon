using System.Net;
using Ideon.API.DTOs.Categories;
using Ideon.Tests.Factories;

namespace Ideon.Tests.Integration;
//these are integration tests for the Categories API endpoints, which verify the behavior of the API when retrieving category information. They ensure that the API correctly handles requests for category data and returns the expected responses.
[Collection("Ideon API")]
//this class contains integration tests for the Categories API endpoints, which verify the behavior of the API when retrieving category information. It ensures that the API correctly handles requests for category data and returns the expected responses.
public sealed class CategoriesApiTests
{
    private readonly HttpClient _client;

    public CategoriesApiTests(IdeonWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }
    //this test checks that the GetCategoryById endpoint returns an OK response with the expected category data when accessed with a valid category ID. It verifies that the API correctly retrieves and returns the category information for the specified ID.
    [Fact]
    public async Task GetCategoryById_ReturnsSeededCategory()
    {
        using var response = await _client.GetAsync("/api/categories/2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var category = await IntegrationApiTestSupport.ReadRequiredAsync<CategoryResponseDto>(
            response.Content);
        Assert.Equal(2, category.Id);
        Assert.Equal("Technology", category.Name);
    }
}
