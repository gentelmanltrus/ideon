using Ideon.API.Controllers;
using Ideon.API.DTOs.Categories;
using Ideon.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Ideon.Tests.Unit;
//tests for the CategoriesController class, which handles category-related operations
public class CategoriesControllerTests
{   
    //this test checks that the GetAll method returns an OkObjectResult with the expected list of categories. It verifies that the controller correctly calls the ICategoryService and returns the appropriate response.
    [Fact]
    public async Task GetAll_ReturnsCategories()
    {
        var categories = new[] { new CategoryResponseDto { Id = 1, Name = "Technology" } };
        var controller = new CategoriesController(
            new CategoryServiceStub { Categories = categories });

        var result = await controller.GetAll();

        Assert.Same(categories, Assert.IsType<OkObjectResult>(result.Result).Value);
    }
    // this test checks that the GetById method returns an OkObjectResult with the expected category when it exists. It verifies that the controller correctly calls the ICategoryService and returns the appropriate response
    [Fact]
    public async Task GetById_ReturnsCategory_WhenItExists()
    {
        var category = new CategoryResponseDto { Id = 1, Name = "Technology" };
        var service = new CategoryServiceStub { Category = category };
        var controller = new CategoriesController(service);

        var result = await controller.GetById(1);

        Assert.Same(category, Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(1, service.LastId);
    }
    //this test checks that the GetById method returns a NotFoundResult when the category does not exist. It verifies that the controller correctly handles cases where the ICategoryService returns null, indicating that the requested category could not be found.
    [Fact]
    public async Task GetById_ReturnsNotFound_WhenCategoryIsMissing()
    {
        var service = new CategoryServiceStub();
        var controller = new CategoriesController(service);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
        Assert.Equal(999, service.LastId);
    }
    //this is a stub implementation of the ICategoryService interface used for testing purposes. It allows you to control the behavior of the service methods and verify that the controller interacts with the service correctly.
    private sealed class CategoryServiceStub : ICategoryService
    {
        public IEnumerable<CategoryResponseDto> Categories { get; init; }
            = Array.Empty<CategoryResponseDto>();

        public CategoryResponseDto? Category { get; init; }
        public int LastId { get; private set; }

        public Task<IEnumerable<CategoryResponseDto>> GetAllAsync()
        {
            return Task.FromResult(Categories);
        }

        public Task<CategoryResponseDto?> GetByIdAsync(int id)
        {
            LastId = id;
            return Task.FromResult(Category);
        }
    }
}
